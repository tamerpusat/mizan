using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Mizan.Banking.Persistence;
using Mizan.Messaging;
using Mizan.UseCases;

namespace Mizan.Banking.Tests;

/// <summary>How several instances share the work at the bank. Here the clock moves when a test wants it to.</summary>
public abstract class BankQueueTests(PostgresServer server) : IAsyncLifetime
{
    protected FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 1, 15, 9, 30, 0, TimeSpan.Zero));

    protected ServiceProvider Services { get; private set; } = null!;

    protected static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>How long nobody else touches what somebody has taken.</summary>
    protected abstract TimeSpan Lease { get; }

    public async ValueTask InitializeAsync()
    {
        var database = await server.CreateMigratedDatabaseAsync(typeof(Sql).Assembly, typeof(Messaging.DependencyInjection).Assembly);
        Services = new ServiceCollection()
            .AddLogging()
            .AddMetrics()
            .AddSingleton<TimeProvider>(Clock)
            .AddPersistence(database)
            .AddMessaging("banking", "amqp://nowhere")
            .AddOutbox()
            .BuildServiceProvider(validateScopes: true);
    }

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task What_one_has_taken_the_others_leave_alone()
    {
        var first = await AddAsync();
        Clock.Advance(TimeSpan.FromSeconds(1));
        var second = await AddAsync();

        await using var one = Services.CreateAsyncScope();
        await using var other = Services.CreateAsyncScope();
        await using var stillRunning = one.ServiceProvider.GetRequiredService<IUnitOfWork>().Begin();
        await using var running = other.ServiceProvider.GetRequiredService<IUnitOfWork>().Begin();

        (await ClaimAsync(one.ServiceProvider)).ShouldBe(first);
        (await ClaimAsync(other.ServiceProvider)).ShouldBe(second);
        (await ClaimAsync(other.ServiceProvider)).ShouldBeNull();
    }

    /// <summary>An instance can die while it waits for the bank. Then another one has to ask again.</summary>
    [Fact]
    public async Task What_was_taken_and_never_brought_back_is_free_again_after_a_while()
    {
        var id = await AddAsync();
        (await ClaimAndCommitAsync()).ShouldBe(id);
        (await ClaimAndCommitAsync()).ShouldBeNull();

        Clock.Advance(Lease);

        (await ClaimAndCommitAsync()).ShouldBe(id);
    }

    /// <summary>Adds something that the bank has to be asked about at once.</summary>
    protected abstract Task<Guid> AddAsync();

    protected abstract Task<Guid?> ClaimAsync(IServiceProvider services);

    protected async Task InTransactionAsync(Func<IServiceProvider, Task> action)
    {
        await using var scope = Services.CreateAsyncScope();
        await using var transaction = scope.ServiceProvider.GetRequiredService<IUnitOfWork>().Begin();
        await action(scope.ServiceProvider);
        await transaction.CommitAsync(Cancellation);
    }

    private async Task<Guid?> ClaimAndCommitAsync()
    {
        Guid? claimed = null;
        await InTransactionAsync(async services => claimed = await ClaimAsync(services));
        return claimed;
    }
}
