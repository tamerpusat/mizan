using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Mizan.Ledger.Application.Abstractions.Persistence;
using Mizan.UseCases.Diagnostics;

namespace Mizan.Ledger.Infrastructure.Outbox;

/// <summary>
/// Counts what is waiting in the outbox. The worker cannot do that itself: a worker that has stopped would
/// report nothing at all, and that is exactly when somebody should be told.
/// </summary>
internal sealed partial class OutboxMonitor : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    private readonly IServiceScopeFactory _scopes;
    private readonly TimeProvider _clock;
    private readonly ILogger<OutboxMonitor> _logger;

    /// <summary>Null while it is unknown. No figure is better than one that is out of date.</summary>
    private volatile Count? _latest;

    public OutboxMonitor(
        IServiceScopeFactory scopes, IMeterFactory meters, TimeProvider clock, ILogger<OutboxMonitor> logger)
    {
        _scopes = scopes;
        _clock = clock;
        _logger = logger;

        var meter = meters.Create(Telemetry.Name);
        meter.CreateObservableGauge(
            "mizan.outbox.waiting",
            () => Report(count => count.Waiting),
            unit: "{event}",
            description: "Events that still have to be handled.");
        meter.CreateObservableGauge(
            "mizan.outbox.oldest",
            () => Report(count => count.AgeOfOldest.TotalSeconds),
            unit: "s",
            description: "How long the oldest event has been waiting that nobody has tried to handle yet.");
        meter.CreateObservableGauge(
            "mizan.outbox.given_up",
            () => Report(count => count.GivenUp),
            unit: "{event}",
            description: "Events that failed too often and wait for a person.");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, _clock);
        do
        {
            try
            {
                _latest = await CountAsync(stoppingToken);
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

    private async Task<Count> CountAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var backlog = await scope.ServiceProvider.GetRequiredService<IOutboxQueries>().GetBacklogAsync(cancellationToken);

        // The age is that of this moment. When it is reported, the event may have been handled long since.
        var age = _clock.GetUtcNow() - backlog.OldestUntried;
        return new Count(backlog.Waiting, age ?? TimeSpan.Zero, backlog.GivenUp);
    }

    private IEnumerable<Measurement<T>> Report<T>(Func<Count, T> figure)
        where T : struct =>
        _latest is { } count ? [new Measurement<T>(figure(count))] : [];

    [LoggerMessage(Level = LogLevel.Warning, Message = "What is waiting in the outbox could not be counted")]
    private partial void LogFailed(Exception exception);

    private sealed record Count(long Waiting, TimeSpan AgeOfOldest, long GivenUp);
}
