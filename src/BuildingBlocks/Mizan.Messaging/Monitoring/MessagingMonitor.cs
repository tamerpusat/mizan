using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Mizan.Database;
using Mizan.UseCases.Diagnostics;

namespace Mizan.Messaging.Monitoring;

/// <summary>
/// Counts what is waiting. The workers cannot do that themselves: one that has stopped would report nothing at all,
/// and that is exactly when somebody should be told.
/// </summary>
internal sealed partial class MessagingMonitor : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    private readonly IServiceScopeFactory _scopes;
    private readonly TimeProvider _clock;
    private readonly ILogger<MessagingMonitor> _logger;

    /// <summary>Null while it is unknown. No figure is better than one that is out of date.</summary>
    private volatile Backlog? _latest;

    public MessagingMonitor(
        IServiceScopeFactory scopes, IMeterFactory meters, TimeProvider clock, ILogger<MessagingMonitor> logger)
    {
        _scopes = scopes;
        _clock = clock;
        _logger = logger;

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

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, _clock);
        do
        {
            try
            {
                await using var scope = _scopes.CreateAsyncScope();
                _latest = await scope.ServiceProvider.GetRequiredService<DbSession>()
                    .QuerySingleAsync<Backlog>(Sql.Monitoring.GetBacklog, new { }, stoppingToken);
            }
#pragma warning disable CA1031 // A database that is briefly unreachable must not end the monitor for good.
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                _latest = null;
                LogFailed(exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private double AgeOf(DateTimeOffset? occurredAt) => (_clock.GetUtcNow() - occurredAt)?.TotalSeconds ?? 0;

    private IEnumerable<Measurement<T>> Report<T>(Func<Backlog, T> figure)
        where T : struct =>
        _latest is { } backlog ? [new Measurement<T>(figure(backlog))] : [];

    [LoggerMessage(Level = LogLevel.Warning, Message = "The messages that are waiting could not be counted")]
    private partial void LogFailed(Exception exception);
}
