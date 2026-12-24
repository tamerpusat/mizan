using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Mizan.Hosting;

/// <summary>
/// Takes on only what can be finished soon, and turns the rest away at once. Without this, requests pile up
/// until nobody gets an answer any more, or until the process has no sockets left and dies.
/// </summary>
public static class OverloadProtection
{
    public static IServiceCollection AddOverloadProtection(
        this IServiceCollection services, IConfiguration configuration)
    {
        var limits = LimitsIn(configuration);
        var usual = new ConcurrencyLimiterOptions
        {
            PermitLimit = limits.RequestsAtOnce,
            QueueLimit = limits.RequestsWaiting,
        };
        var heavy = new ConcurrencyLimiterOptions
        {
            PermitLimit = Math.Max(1, Environment.ProcessorCount / 2),
            QueueLimit = limits.HeavyRequestsWaiting,
        };

        return services.AddConnectionLimit(configuration).AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context => context switch
            {
                _ when context.GetEndpoint()?.Metadata.GetMetadata<KeepsProcessorBusyMark>() is not null =>
                    RateLimitPartition.GetConcurrencyLimiter("heavy", _ => heavy),
                _ when context.Request.Path.StartsWithSegments("/api") =>
                    RateLimitPartition.GetConcurrencyLimiter("usual", _ => usual),
                _ => RateLimitPartition.GetNoLimiter("other"),
            });
            options.OnRejected = AnswerAsync;
        });
    }

    /// <summary>Every connection costs memory and a file handle, also when nobody has asked for anything yet.</summary>
    public static IServiceCollection AddConnectionLimit(this IServiceCollection services, IConfiguration configuration) =>
        services.Configure<KestrelServerOptions>(kestrel =>
            kestrel.Limits.MaxConcurrentConnections = LimitsIn(configuration).Connections);

    /// <summary>
    /// For endpoints that calculate instead of waiting for a database, such as those that hash a password. When
    /// many people use them at the same moment, they wait for each other, and everybody else goes on.
    /// </summary>
    public static TBuilder KeepsProcessorBusy<TBuilder>(this TBuilder endpoints)
        where TBuilder : IEndpointConventionBuilder =>
        endpoints.WithMetadata(new KeepsProcessorBusyMark());

    /// <summary>Whoever asks too often is told so. Everybody else is not to blame, and may try again soon.</summary>
    public static ValueTask AnswerAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var response = context.HttpContext.Response;
        var asksTooOften = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait);

        response.StatusCode = asksTooOften ? StatusCodes.Status429TooManyRequests : StatusCodes.Status503ServiceUnavailable;
        response.Headers.RetryAfter = asksTooOften ? $"{Math.Ceiling(wait.TotalSeconds)}" : "1";
        return ValueTask.CompletedTask;
    }

    private static OverloadOptions LimitsIn(IConfiguration configuration) =>
        configuration.GetSection(OverloadOptions.Section).Get<OverloadOptions>() ?? new OverloadOptions();

    private sealed class KeepsProcessorBusyMark;
}
