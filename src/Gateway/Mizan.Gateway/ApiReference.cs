using Scalar.AspNetCore;

namespace Mizan.Gateway;

/// <summary>One page for the interfaces of all services. The routes to their documents are in appsettings.Development.json.</summary>
internal static class ApiReference
{
    public const string Path = "/docs";

    public static void MapApiReference(this IEndpointRouteBuilder app) =>
        app.MapScalarApiReference(Path, options => options
            .WithTitle("Mizan")
            .AddDocument("ledger", "Ledger", "/openapi/ledger.json")
            .AddDocument("notifications", "Notifications", "/openapi/notifications.json")
            .AddDocument("risk", "Risk", "/openapi/risk.json")
            .AddDocument("banking", "Banking", "/openapi/banking.json"));
}
