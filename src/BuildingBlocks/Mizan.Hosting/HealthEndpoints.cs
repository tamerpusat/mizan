using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Routing;

namespace Mizan.Hosting;

public static class HealthEndpoints
{
    /// <summary>
    /// One question for whoever restarts the process when it hangs, and one for whoever sends it requests. If
    /// the database is gone, a restart does not help, but requests should go to another instance.
    /// </summary>
    public static void MapHealth(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/ready");
    }
}
