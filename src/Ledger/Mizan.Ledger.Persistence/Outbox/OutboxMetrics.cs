using System.Diagnostics;
using System.Diagnostics.Metrics;
using Mizan.UseCases.Diagnostics;

namespace Mizan.Ledger.Persistence.Outbox;

/// <summary>Whether the news gets through, and how late it is.</summary>
internal sealed class OutboxMetrics
{
    private readonly Histogram<double> _delay;
    private readonly Counter<long> _failures;

    public OutboxMetrics(IMeterFactory meters)
    {
        var meter = meters.Create(Telemetry.Name);
        _delay = meter.CreateHistogram(
            "mizan.outbox.delay",
            unit: "s",
            description: "The time from an event until all its handlers were done.",
            tags: null,
            advice: new InstrumentAdvice<double>
            {
                HistogramBucketBoundaries = [0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30, 60, 300],
            });
        _failures = meter.CreateCounter<long>(
            "mizan.outbox.failures", unit: "{attempt}", description: "Attempts to handle an event that failed.");
    }

    public void RecordHandled(string eventType, TimeSpan delay) =>
        _delay.Record(delay.TotalSeconds, new TagList { { "mizan.event", eventType } });

    public void RecordFailure(string eventType) =>
        _failures.Add(1, new TagList { { "mizan.event", eventType } });
}
