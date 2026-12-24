using System.Diagnostics.Metrics;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Mizan.Application;
using Mizan.Application.Abstractions.Persistence;
using Mizan.Application.Abstractions.Security;
using Mizan.Application.Notifications;
using Mizan.Application.Operations;
using Mizan.Application.Wallets;
using Mizan.Domain.Ledger;
using Mizan.Domain.Users;
using Mizan.Domain.Wallets;
using Mizan.UnitTests.Domain;
using NSubstitute;

namespace Mizan.UnitTests.Application;

/// <summary>
/// The real application layer, with MediatR and every pipeline behavior in its real order. Only what
/// lies outside it (database, tokens, clock) is replaced.
/// </summary>
internal sealed class ApplicationFixture : IDisposable
{
    private readonly ServiceProvider _services;

    public ApplicationFixture()
    {
        CurrentUser.Id.Returns(UserId);
        UnitOfWork.BeginAsync(Arg.Any<CancellationToken>()).Returns(Transaction);
        IdempotencyStore
            .TryReserveAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(true);
        TokenIssuer.Issue(Arg.Any<User>()).Returns(new AccessToken("token", TestData.Now.AddHours(1)));

        _services = new ServiceCollection()
            .AddLogging()
            .AddMetrics()
            .AddApplication()
            .AddSingleton<TimeProvider>(Clock)
            .AddSingleton(CurrentUser)
            .AddSingleton(IdempotencyStore)
            .AddSingleton(Ledger)
            .AddSingleton(Substitute.For<INotificationRepository>())
            .AddSingleton(Substitute.For<IOperationsQueries>())
            .AddSingleton(PasswordHasher)
            .AddSingleton(TokenIssuer)
            .AddSingleton(UnitOfWork)
            .AddSingleton(Users)
            .AddSingleton(WalletQueries)
            .AddSingleton(Wallets)
            .BuildServiceProvider();

        Sender = _services.GetRequiredService<ISender>();
        Meters = _services.GetRequiredService<IMeterFactory>();
    }

    public Guid UserId { get; } = Guid.NewGuid();

    public ISender Sender { get; }

    public IMeterFactory Meters { get; }

    public FakeTimeProvider Clock { get; } = new(TestData.Now);

    public ICurrentUser CurrentUser { get; } = Substitute.For<ICurrentUser>();

    public IIdempotencyStore IdempotencyStore { get; } = Substitute.For<IIdempotencyStore>();

    public ILedgerRepository Ledger { get; } = Substitute.For<ILedgerRepository>();

    public IPasswordHasher PasswordHasher { get; } = Substitute.For<IPasswordHasher>();

    public ITokenIssuer TokenIssuer { get; } = Substitute.For<ITokenIssuer>();

    public IUnitOfWorkTransaction Transaction { get; } = Substitute.For<IUnitOfWorkTransaction>();

    public IUnitOfWork UnitOfWork { get; } = Substitute.For<IUnitOfWork>();

    public IUserRepository Users { get; } = Substitute.For<IUserRepository>();

    public IWalletQueries WalletQueries { get; } = Substitute.For<IWalletQueries>();

    public IWalletRepository Wallets { get; } = Substitute.For<IWalletRepository>();

    /// <summary>Puts a wallet of the current user in the repository and makes deposits to it possible.</summary>
    public Wallet GivenMyWallet(decimal balance = 0, WalletStatus status = WalletStatus.Active)
    {
        var wallet = Wallet.Restore(
            Guid.NewGuid(),
            WalletNumber.Generate(),
            UserId,
            TestData.Lira(balance),
            TestData.Lira(Wallet.DefaultDailyTransferLimit),
            status,
            TestData.Now);

        Wallets.GetForUpdateAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns([wallet]);
        Ledger.GetSettlementAccountAsync(wallet.Currency, Arg.Any<CancellationToken>()).Returns(TestData.Settlement());
        return wallet;
    }

    public void Dispose() => _services.Dispose();
}
