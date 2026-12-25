using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Mizan.Banking.Application.Payouts;
using Mizan.Banking.Domain.Payouts;
using Mizan.Banking.Persistence;
using Mizan.Messaging;
using Mizan.UseCases;
using Mizan.UseCases.Diagnostics;

namespace Mizan.Banking.Tests.Payouts;

/// <summary>How several instances share the work, and how the work is counted. Here the clock moves when a test wants it to.</summary>
public sealed class PayoutStorageTests(PostgresServer server) : IAsyncLifetime
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 1, 15, 9, 30, 0, TimeSpan.Zero));
    private ServiceProvider _services = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        var database = await server.CreateMigratedDatabaseAsync(typeof(Sql).Assembly, typeof(Messaging.DependencyInjection).Assembly);
        _services = new ServiceCollection()
            .AddLogging()
            .AddMetrics()
            .AddSingleton<TimeProvider>(_clock)
            .AddPersistence(database)
            .AddMessaging("banking", "amqp://nowhere")
            .AddOutbox()
            .BuildServiceProvider(validateScopes: true);
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    [Fact]
    public async Task What_one_has_taken_the_others_leave_alone()
    {
        var first = await RequestAsync();
        _clock.Advance(TimeSpan.FromSeconds(1));
        var second = await RequestAsync();

        await using var one = _services.CreateAsyncScope();
        await using var other = _services.CreateAsyncScope();
        await using var stillRunning = one.ServiceProvider.GetRequiredService<IUnitOfWork>().Begin();
        await using var running = other.ServiceProvider.GetRequiredService<IUnitOfWork>().Begin();

        (await ClaimAsync(one.ServiceProvider)).ShouldBe(first);
        (await ClaimAsync(other.ServiceProvider)).ShouldBe(second);
        (await ClaimAsync(other.ServiceProvider)).ShouldBeNull();
    }

    /// <summary>An instance can die while it waits for the bank. Then another one has to ask again.</summary>
    [Fact]
    public async Task What_was_taken_and_never_brought_back_is_free_again_after_a_minute()
    {
        var id = await RequestAsync();
        (await ClaimAndCommitAsync()).ShouldBe(id);
        (await ClaimAndCommitAsync()).ShouldBeNull();

        _clock.Advance(PayoutDesk.TimeToAsk);

        (await ClaimAndCommitAsync()).ShouldBe(id);
    }

    [Fact]
    public async Task Everything_about_a_payout_is_kept()
    {
        var id = await RequestAsync();
        await ChangeAsync(id, payout => payout.WaitLonger(_clock.GetUtcNow()));
        await ChangeAsync(id, payout =>
        {
            (payout.Status, payout.Unanswered, payout.NextStepAt)
                .ShouldBe((PayoutStatus.Waiting, 1, _clock.GetUtcNow().AddSeconds(2)));
            payout.Learn(new BankAnswer(PayoutStatus.Rejected, RejectionReason.AccountBlocked), _clock.GetUtcNow(), TimeSpan.Zero);
        });

        await ChangeAsync(id, payout =>
        {
            (payout.Status, payout.Reason, payout.NextStepAt, payout.FinishedAt)
                .ShouldBe((PayoutStatus.Rejected, RejectionReason.AccountBlocked, null, _clock.GetUtcNow()));
            payout.Order.ShouldBe(new TransferOrder(id, 60, "TRY", "TR330006100519786457841326", "Ayşe Yılmaz"));
        });
    }

    /// <summary>What an alert is about: money that is neither here nor there. A payout that is finished does not count.</summary>
    [Fact]
    public async Task It_is_measured_how_long_money_has_been_on_its_way()
    {
        var done = await RequestAsync();
        _clock.Advance(TimeSpan.FromMinutes(1));
        await RequestAsync();
        _clock.Advance(TimeSpan.FromMinutes(1));
        await RequestAsync();
        await ChangeAsync(done, payout => payout.Learn(new BankAnswer(PayoutStatus.Completed), _clock.GetUtcNow(), TimeSpan.Zero));
        using var unfinished = Measure<long>("mizan.payouts.unfinished");
        using var oldest = Measure<double>("mizan.payouts.oldest");

        var monitor = _services.GetServices<IHostedService>().OfType<PayoutMonitor>().Single();
        await monitor.StartAsync(Cancellation);

        (await Eventually.GetAsync(() => ReadAsync(unfinished), values => values.Count > 0))[^1].Value.ShouldBe(2);
        (await ReadAsync(oldest))[^1].Value.ShouldBe(60);
        await monitor.StopAsync(Cancellation);

        MetricCollector<T> Measure<T>(string name)
            where T : struct => new(_services.GetRequiredService<IMeterFactory>(), Telemetry.Name, name);

        static Task<IReadOnlyList<CollectedMeasurement<T>>> ReadAsync<T>(MetricCollector<T> collector)
            where T : struct
        {
            collector.RecordObservableInstruments();
            return Task.FromResult(collector.GetMeasurementSnapshot());
        }
    }

    private async Task<Guid> RequestAsync()
    {
        var id = Guid.CreateVersion7();
        await InTransactionAsync(services => services.GetRequiredService<IPayoutRepository>().AddAsync(
            Payout.Request(new TransferOrder(id, 60, "TRY", "TR330006100519786457841326", "Ayşe Yılmaz"), _clock.GetUtcNow()),
            Cancellation));
        return id;
    }

    private Task ChangeAsync(Guid id, Action<Payout> change) => InTransactionAsync(async services =>
    {
        var payouts = services.GetRequiredService<IPayoutRepository>();
        var payout = (await payouts.GetForUpdateAsync(id, Cancellation))!;
        change(payout);
        await payouts.UpdateAsync(payout, Cancellation);
    });

    private async Task<Guid?> ClaimAndCommitAsync()
    {
        Guid? claimed = null;
        await InTransactionAsync(async services => claimed = await ClaimAsync(services));
        return claimed;
    }

    private async Task<Guid?> ClaimAsync(IServiceProvider services) =>
        (await services.GetRequiredService<IPayoutQueue>().ClaimNextAsync(
            _clock.GetUtcNow(), _clock.GetUtcNow() + PayoutDesk.TimeToAsk, Cancellation))?.Order.Reference;

    private async Task InTransactionAsync(Func<IServiceProvider, Task> action)
    {
        await using var scope = _services.CreateAsyncScope();
        await using var transaction = scope.ServiceProvider.GetRequiredService<IUnitOfWork>().Begin();
        await action(scope.ServiceProvider);
        await transaction.CommitAsync(Cancellation);
    }
}
