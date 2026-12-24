using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace Mizan.Api.Startup;

/// <summary>
/// Takes on only what can be finished soon, and turns the rest away at once. Without this, requests pile up
/// until nobody gets an answer any more, or until the process has no sockets left and dies.
/// </summary>
internal static class OverloadProtection
{
    public static IServiceCollection AddOverloadProtection(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connections = configuration.GetValue("Overload:Connections", 10_000);
        services.Configure<KestrelServerOptions>(kestrel => kestrel.Limits.MaxConcurrentConnections = connections);

        var api = new ConcurrencyLimiterOptions
        {
            // Twice as many at once are not done any sooner. They only take twice as long, and need more database
            // connections: docs/adr/0012-load-test.md
            PermitLimit = configuration.GetValue("Overload:RequestsAtOnce", 20),
            QueueLimit = configuration.GetValue("Overload:RequestsWaiting", 200),
        };
        var signIn = new ConcurrencyLimiterOptions
        {
            // Hashing a password keeps a processor busy, by design. When many people sign in at the same moment,
            // they wait for each other, and the payments of all others go on.
            PermitLimit = Math.Max(1, Environment.ProcessorCount / 2),
            QueueLimit = configuration.GetValue("Overload:SignInsWaiting", 40),
        };

        return services.Configure<RateLimiterOptions>(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context => context.Request.Path switch
            {
                var path when path.StartsWithSegments("/api/v1/auth") =>
                    RateLimitPartition.GetConcurrencyLimiter("sign-in", _ => signIn),
                var path when path.StartsWithSegments("/api") =>
                    RateLimitPartition.GetConcurrencyLimiter("api", _ => api),
                _ => RateLimitPartition.GetNoLimiter("other"),
            });
            options.OnRejected = AnswerAsync;
        });
    }

    /// <summary>Whoever asks too often is told so. Everybody else is not to blame, and may try again soon.</summary>
    private static ValueTask AnswerAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var response = context.HttpContext.Response;
        var asksTooOften = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait);

        response.StatusCode = asksTooOften ? StatusCodes.Status429TooManyRequests : StatusCodes.Status503ServiceUnavailable;
        response.Headers.RetryAfter = asksTooOften ? $"{Math.Ceiling(wait.TotalSeconds)}" : "1";
        return ValueTask.CompletedTask;
    }
}
