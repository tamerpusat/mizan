using System.Diagnostics;

namespace Mizan.UseCases.Diagnostics;

/// <summary>
/// The name under which the application reports what it does. It uses what .NET has on board, so nothing
/// below the API knows who is listening, or whether anybody is.
/// </summary>
public static class Telemetry
{
    public const string Name = "Mizan";

    public static readonly ActivitySource Spans = new(Name);

    /// <summary>For what happens because of something else, but later and somewhere else.</summary>
    /// <param name="traceParent">The trace of that something else, written as in the header of W3C Trace Context.</param>
    /// <param name="name">What happens now.</param>
    /// <param name="kind">Whether somebody sends a message or receives one.</param>
    public static Activity? ContinueTrace(string? traceParent, string name, ActivityKind kind)
    {
        _ = ActivityContext.TryParse(traceParent, traceState: null, isRemote: true, out var origin);
        return Spans.StartActivity(name, kind, origin);
    }
}
