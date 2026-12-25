using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Mizan.Database;
using Mizan.UseCases.Diagnostics;
using Mizan.Workers;

namespace Mizan.Messaging.Monitoring;

/// <summary>Counts the messages that are waiting.</summary>
internal sealed class MessagingMonitor : PeriodicReading<Backlog>
{
    public MessagingMonitor(
        IServiceScopeFactory scopes, IMeterFactory meters, TimeProvider clock, ILogger<MessagingMonitor> logger)
        : base(scopes, clock, logger)
    {
        var meter = meters.Create(Telemetry.Name);
        meter.CreateObservableGauge(
            "mizan.outbox.waiting",
            () => Report(backlog => backlog.ToSend),
            unit: "{message}",
            description: "Messages that the broker has not got yet.");
        meter.CreateObservableGauge(
            "mizan.outbox.oldest",
            () => Report(backlog => AgeOf(backlog.OldestToSend)),
            unit: "s",
            description: "How long the oldest of them has been waiting.");
        meter.CreateObservableGauge(
            "mizan.inbox.waiting",
            () => Report(backlog => backlog.ToHandle),
            unit: "{message}",
            description: "Messages that have arrived and are not dealt with.");
        meter.CreateObservableGauge(
            "mizan.inbox.oldest",
            () => Report(backlog => AgeOf(backlog.OldestToHandle)),
            unit: "s",
            description: "How long the oldest message has been waiting that nobody has tried to handle yet.");
        meter.CreateObservableGauge(
            "mizan.inbox.given_up",
            () => Report(backlog => backlog.GivenUp),
            unit: "{message}",
            description: "Messages that failed too often and wait for a person.");
    }

    protected override Task<Backlog> ReadAsync(IServiceProvider services, CancellationToken cancellationToken) =>
        services.GetRequiredService<DbSession>()
            .QuerySingleAsync<Backlog>(Sql.Monitoring.GetBacklog, new { }, cancellationToken);
}
