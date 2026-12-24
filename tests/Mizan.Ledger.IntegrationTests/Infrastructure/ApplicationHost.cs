using System.Diagnostics.Metrics;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Mizan.Database;
using Mizan.Ledger.Application;
using Mizan.Ledger.Application.Payments;
using Mizan.Ledger.Application.Payments.DepositMoney;
using Mizan.Ledger.Application.Payments.TransferMoney;
using Mizan.Ledger.Application.Wallets;
using Mizan.Ledger.Application.Wallets.OpenWallet;
using Mizan.Ledger.Domain.Users;
using Mizan.Ledger.Persistence;
using Mizan.UseCases;

namespace Mizan.Ledger.IntegrationTests.Infrastructure;

/// <summary>
/// The application and persistence layers without the API: no HTTP and no background worker, and a clock
/// that only moves when a test moves it. For tests about time and about the outbox.
/// </summary>
internal sealed class ApplicationHost : IAsyncDisposable
{
    private readonly ServiceProvider _services;

    private ApplicationHost(string connectionString, Action<IServiceCollection>? configure)
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddMetrics()
            .AddApplication()
            .AddPersistence(connectionString)
            .AddSingleton<TimeProvider>(Clock)
            .AddScoped<TestUser>()
            .AddScoped<ICurrentUser>(provider => provider.GetRequiredService<TestUser>());
        configure?.Invoke(services);
        _services = services.BuildServiceProvider(validateScopes: true);
    }

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 1, 15, 9, 30, 0, TimeSpan.Zero));

    public IMeterFactory Meters => _services.GetRequiredService<IMeterFactory>();

    public static async Task<ApplicationHost> StartAsync(
        PostgresServer server, Action<IServiceCollection>? configure = null, int maxConnections = 20) =>
        new($"{await server.CreateLedgerDatabaseAsync()};Maximum Pool Size={maxConnections}", configure);

    /// <summary>Runs something in a scope of its own, the way a request would.</summary>
    public async Task<T> InScopeAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = _services.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    public Task<Result<TransactionReceipt>> TransferAsync(TestWallet from, TestWallet to, decimal amount) =>
        SendAsync(from.OwnerId, new TransferMoneyCommand(from.Id, to.Number, amount, null, Guid.NewGuid().ToString()));

    public async Task<TestWallet> NewWalletAsync(decimal balance)
    {
        var owner = User.Register(
            new EmailAddress($"{Guid.NewGuid():N}@mizan.test"), "Test Customer", "hash", UserRole.Customer, Clock.GetUtcNow());
        await InScopeAsync(services =>
            services.GetRequiredService<IUserRepository>().TryAddAsync(owner, TestContext.Current.CancellationToken));

        WalletSummary wallet = (await SendAsync(owner.Id, new OpenWalletCommand("TRY"))).Value;
        if (balance > 0)
        {
            var deposited = await SendAsync(
                owner.Id, new DepositMoneyCommand(wallet.Id, balance, Guid.NewGuid().ToString()));
            deposited.IsSuccess.ShouldBeTrue();
        }

        return new TestWallet(wallet.Id, wallet.Number, owner.Id);
    }

    public Task<TResponse> SendAsync<TResponse>(Guid userId, IRequest<TResponse> request) => InScopeAsync(services =>
    {
        services.GetRequiredService<TestUser>().Id = userId;
        return services.GetRequiredService<ISender>().Send(request, TestContext.Current.CancellationToken);
    });

    public Task<IReadOnlyList<T>> QueryAsync<T>(string sql) => InScopeAsync(services =>
        services.GetRequiredService<DbSession>().QueryAsync<T>(sql, null, TestContext.Current.CancellationToken));

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    internal sealed record TestWallet(Guid Id, string Number, Guid OwnerId);

    private sealed class TestUser : ICurrentUser
    {
        public Guid Id { get; set; }
    }
}
