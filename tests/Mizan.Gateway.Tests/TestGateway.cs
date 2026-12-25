using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Mizan.Gateway.Tests;

/// <summary>The complete gateway, configured as in production, in front of a service that plays all of them.</summary>
public sealed class TestGateway(string serviceAddress) : WebApplicationFactory<Program>
{
    public const int SignInsPerMinute = 3;

    /// <summary>The names under which the gateway knows the services.</summary>
    private static readonly string[] Names = ["ledger", "notifications", "risk", "banking"];

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("RateLimiting:AuthRequestsPerMinute", $"{SignInsPerMinute}");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        foreach (var name in Names)
        {
            builder.UseSetting($"ReverseProxy:Clusters:{name}:Destinations:{name}:Address", serviceAddress);
        }
    }
}
