using System.Diagnostics.Metrics;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Mizan.Ledger.Application;
using Mizan.Ledger.Application.Auth;
using Mizan.Ledger.Application.Operations;
using Mizan.Ledger.Application.Wallets;
using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Users;
using Mizan.Ledger.Domain.Wallets;
using Mizan.Ledger.UnitTests.Domain;
using Mizan.UseCases;
using NSubstitute;

namespace Mizan.Ledger.UnitTests.Application;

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
        UnitOfWork.Begin().Returns(Transaction);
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

    /// <summary>Puts a wallet of the current user in the repository and makes withdrawals from it possible.</summary>
    public Wallet GivenMyWallet(decimal balance = 1_000, WalletStatus status = WalletStatus.Active)
    {
        var wallet = Wallet.Restore(
            Guid.NewGuid(),
            WalletNumber.Generate(),
            new WalletOwner(UserId, "Test Customer"),
            TestData.Lira(balance),
            TestData.Lira(Wallet.DefaultDailyTransferLimit),
            status,
            frozenForCase: null,
            riskRequestedAt: null,
            TestData.Now);

        Wallets.GetForUpdateAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns([wallet]);
        Ledger.GetHouseAccountsAsync(wallet.Currency, Arg.Any<CancellationToken>()).Returns(TestData.House());
        Ledger.GetSentSinceAsync(wallet.Id, wallet.Currency, Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(TestData.Lira(0));
        return wallet;
    }

    public void Dispose() => _services.Dispose();
}
