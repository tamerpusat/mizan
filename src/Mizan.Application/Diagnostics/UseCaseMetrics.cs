using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Mizan.Application.Diagnostics;

/// <summary>
/// One histogram for all use cases. It answers how many payments there were, how long they took, and how
/// many were refused and why.
/// </summary>
internal sealed class UseCaseMetrics(IMeterFactory meters)
{
    private readonly Histogram<double> _duration = meters.Create(Telemetry.Name).CreateHistogram(
        "mizan.use_case.duration",
        unit: "s",
        description: "How long a use case took.",
        tags: null,
        advice: new InstrumentAdvice<double>
        {
            HistogramBucketBoundaries = [0.001, 0.0025, 0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10],
        });

    /// <param name="useCase">The name of the command or query.</param>
    /// <param name="outcome">One of a few words, so that they can be counted.</param>
    /// <param name="error">The code of the refusal or the type of the exception, if there was one.</param>
    /// <param name="duration">From the first pipeline behavior to the last.</param>
    public void Record(string useCase, string outcome, string? error, TimeSpan duration)
    {
        var tags = new TagList { { "mizan.use_case", useCase }, { "mizan.outcome", outcome } };
        if (error is not null)
        {
            tags.Add("error.type", error);
        }

        _duration.Record(duration.TotalSeconds, tags);
    }
}
