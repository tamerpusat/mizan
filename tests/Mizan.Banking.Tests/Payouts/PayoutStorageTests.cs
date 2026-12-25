using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Hosting;
using Mizan.Banking.Application.Payouts;
using Mizan.Banking.Domain.Payouts;
using Mizan.Banking.Persistence;
using Mizan.UseCases.Diagnostics;

namespace Mizan.Banking.Tests.Payouts;

/// <summary>How the payouts are stored and shared, and how the work is counted.</summary>
public sealed class PayoutStorageTests(PostgresServer server) : BankQueueTests(server)
{
    protected override TimeSpan Lease => PayoutDesk.TimeToAsk;

    [Fact]
    public async Task Everything_about_a_payout_is_kept()
    {
        var id = await AddAsync();
        await ChangeAsync(id, payout => payout.WaitLonger(Clock.GetUtcNow()));
        await ChangeAsync(id, payout =>
        {
            (payout.Status, payout.Unanswered, payout.NextStepAt)
                .ShouldBe((PayoutStatus.Waiting, 1, Clock.GetUtcNow().AddSeconds(2)));
            payout.Learn(new BankAnswer(PayoutStatus.Rejected, RejectionReason.AccountBlocked), Clock.GetUtcNow(), TimeSpan.Zero);
        });

        await ChangeAsync(id, payout =>
        {
            (payout.Status, payout.Reason, payout.NextStepAt, payout.FinishedAt)
                .ShouldBe((PayoutStatus.Rejected, RejectionReason.AccountBlocked, null, Clock.GetUtcNow()));
            payout.Order.ShouldBe(new TransferOrder(id, 60, "TRY", "TR330006100519786457841326", "Ayşe Yılmaz"));
        });
    }

    /// <summary>What an alert is about: money that is neither here nor there. A payout that is finished does not count.</summary>
    [Fact]
    public async Task It_is_measured_how_long_money_has_been_on_its_way()
    {
        var done = await AddAsync();
        Clock.Advance(TimeSpan.FromMinutes(1));
        await AddAsync();
        Clock.Advance(TimeSpan.FromMinutes(1));
        await AddAsync();
        await ChangeAsync(done, payout => payout.Learn(new BankAnswer(PayoutStatus.Completed), Clock.GetUtcNow(), TimeSpan.Zero));
        using var unfinished = Measure<long>("mizan.payouts.unfinished");
        using var oldest = Measure<double>("mizan.payouts.oldest");

        var monitor = Services.GetServices<IHostedService>().OfType<PayoutMonitor>().Single();
        await monitor.StartAsync(Cancellation);

        (await Eventually.GetAsync(() => ReadAsync(unfinished), values => values.Count > 0))[^1].Value.ShouldBe(2);
        (await ReadAsync(oldest))[^1].Value.ShouldBe(60);
        await monitor.StopAsync(Cancellation);

        MetricCollector<T> Measure<T>(string name)
            where T : struct => new(Services.GetRequiredService<IMeterFactory>(), Telemetry.Name, name);

        static Task<IReadOnlyList<CollectedMeasurement<T>>> ReadAsync<T>(MetricCollector<T> collector)
            where T : struct
        {
            collector.RecordObservableInstruments();
            return Task.FromResult(collector.GetMeasurementSnapshot());
        }
    }

    protected override async Task<Guid> AddAsync()
    {
        var id = Guid.CreateVersion7();
        await InTransactionAsync(services => services.GetRequiredService<IPayoutRepository>().AddAsync(
            Payout.Request(new TransferOrder(id, 60, "TRY", "TR330006100519786457841326", "Ayşe Yılmaz"), Clock.GetUtcNow()),
            Cancellation));
        return id;
    }

    protected override async Task<Guid?> ClaimAsync(IServiceProvider services) =>
        (await services.GetRequiredService<IPayoutQueue>().ClaimNextAsync(
            Clock.GetUtcNow(), Clock.GetUtcNow() + Lease, Cancellation))?.Order.Reference;

    private Task ChangeAsync(Guid id, Action<Payout> change) => InTransactionAsync(async services =>
    {
        var payouts = services.GetRequiredService<IPayoutRepository>();
        var payout = (await payouts.GetForUpdateAsync(id, Cancellation))!;
        change(payout);
        await payouts.UpdateAsync(payout, Cancellation);
    });
}
