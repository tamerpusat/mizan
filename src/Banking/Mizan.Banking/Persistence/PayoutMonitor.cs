using System.Diagnostics.Metrics;
using Mizan.Database;
using Mizan.UseCases.Diagnostics;
using Mizan.Workers;

namespace Mizan.Banking.Persistence;

/// <summary>Counts the payouts of which nobody knows yet what has become of them.</summary>
internal sealed class PayoutMonitor : PeriodicReading<PayoutBacklog>
{
    public PayoutMonitor(
        IServiceScopeFactory scopes, IMeterFactory meters, TimeProvider clock, ILogger<PayoutMonitor> logger)
        : base(scopes, clock, logger)
    {
        var meter = meters.Create(Telemetry.Name);
        meter.CreateObservableGauge(
            "mizan.payouts.unfinished",
            () => Report(backlog => backlog.Unfinished),
            unit: "{payout}",
            description: "Payouts that the bank has neither made nor rejected yet.");
        meter.CreateObservableGauge(
            "mizan.payouts.oldest",
            () => Report(backlog => AgeOf(backlog.Oldest)),
            unit: "s",
            description: "For how long the oldest of them has been waiting.");
    }

    protected override Task<PayoutBacklog> ReadAsync(IServiceProvider services, CancellationToken cancellationToken) =>
        services.GetRequiredService<DbSession>()
            .QuerySingleAsync<PayoutBacklog>(Sql.Payouts.GetBacklog, new { }, cancellationToken);
}

internal sealed record PayoutBacklog(long Unfinished, DateTimeOffset? Oldest);
