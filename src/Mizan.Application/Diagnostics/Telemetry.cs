using System.Diagnostics;

namespace Mizan.Application.Diagnostics;

/// <summary>
/// The name under which the application reports what it does. It uses what .NET has on board, so nothing
/// below the API knows who is listening, or whether anybody is.
/// </summary>
public static class Telemetry
{
    public const string Name = "Mizan";

    public static readonly ActivitySource Spans = new(Name);
}
