using System.Diagnostics;
using System.Diagnostics.Metrics;
using Mizan.UseCases.Diagnostics;

namespace Mizan.Messaging.Monitoring;

/// <summary>Whether messages get through, and how late they are.</summary>
internal sealed class MessagingMetrics
{
    private readonly Histogram<double> _delay;
    private readonly Counter<long> _failures;

    public MessagingMetrics(IMeterFactory meters)
    {
        var meter = meters.Create(Telemetry.Name);
        _delay = meter.CreateHistogram(
            "mizan.inbox.delay",
            unit: "s",
            description: "From the moment when something happened until this service had dealt with the message about it.",
            tags: null,
            advice: new InstrumentAdvice<double>
            {
                HistogramBucketBoundaries = [0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30, 60, 300],
            });
        _failures = meter.CreateCounter<long>(
            "mizan.inbox.failures", unit: "{attempt}", description: "Attempts to handle a message that failed.");
    }

    public void RecordHandled(string message, TimeSpan delay) =>
        _delay.Record(delay.TotalSeconds, new TagList { { "mizan.message", message } });

    public void RecordFailure(string message) =>
        _failures.Add(1, new TagList { { "mizan.message", message } });
}
