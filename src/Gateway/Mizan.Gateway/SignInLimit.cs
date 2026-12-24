using System.Threading.RateLimiting;
using Mizan.Hosting;

namespace Mizan.Gateway;

/// <summary>
/// Slows down password guessing. Only the gateway can do that, because it sees who asks: to the services
/// behind it, all requests come from the same address.
/// </summary>
internal static class SignInLimit
{
    /// <summary>The route in appsettings.json refers to it by this name.</summary>
    private const string Policy = "SignIn";

    public static IServiceCollection AddSignInLimit(this IServiceCollection services, IConfiguration configuration)
    {
        var requestsPerMinute = configuration.GetValue("RateLimiting:AuthRequestsPerMinute", 20);

        return services.AddRateLimiter(options =>
        {
            options.AddPolicy(Policy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = requestsPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                }));
            options.OnRejected = OverloadProtection.AnswerAsync;
        });
    }
}
