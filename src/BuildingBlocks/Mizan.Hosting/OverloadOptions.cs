namespace Mizan.Hosting;

/// <summary>How much an instance takes on. Every number was measured: docs/adr/0012-load-test.md</summary>
public sealed class OverloadOptions
{
    public const string Section = "Overload";

    public int Connections { get; init; } = 10_000;

    /// <summary>
    /// Twice as many at once are not done any sooner. They only take twice as long, and need more database
    /// connections.
    /// </summary>
    public int RequestsAtOnce { get; init; } = 20;

    public int RequestsWaiting { get; init; } = 200;

    public int HeavyRequestsWaiting { get; init; } = 40;
}
