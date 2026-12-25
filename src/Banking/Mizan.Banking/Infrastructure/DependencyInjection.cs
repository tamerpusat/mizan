using System.Net.Http.Headers;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Mizan.Banking.Application.Payouts;
using Mizan.Banking.Domain.Payouts;
using OpenTelemetry.Metrics;
using Polly;

namespace Mizan.Banking.Infrastructure;

internal static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddOptions<BankOptions>()
            .BindConfiguration(BankOptions.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton(provider =>
            new PayoutTiming(provider.GetRequiredService<IOptions<BankOptions>>().Value.AskAgainAfter));

        services.AddSingleton<WebhookSignature>();
        services.AddScoped<PayoutDesk>();
        services.AddBankClient();
        services.ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddMeter("System.Net.Http"));
        for (var i = 0; i < PayoutWorker.AtOnce; i++)
        {
            // Not AddHostedService, which would ignore the second one.
            services.AddSingleton<IHostedService, PayoutWorker>();
        }

        return services;
    }

    private static void AddBankClient(this IServiceCollection services) => services
        .AddHttpClient<IBank, BankClient>((provider, http) =>
        {
            var options = provider.GetRequiredService<IOptions<BankOptions>>().Value;
            http.BaseAddress = options.Address;
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);

            // Below, the bank has to begin with its answer in time. This makes sure that it also gets to the end.
            http.Timeout = options.Patience * 2;
        })

        // No retries here: the payout remembers that it has to be tried again, also if this process does not live that
        // long. But when the bank is down, a thousand payouts should not each wait ten seconds to find that out.
        .AddResilienceHandler("bank", (pipeline, context) => pipeline
            .AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
            {
                MinimumThroughput = 5,
                FailureRatio = 0.5,
                SamplingDuration = TimeSpan.FromSeconds(30),
                BreakDuration = TimeSpan.FromSeconds(15),
            })
            .AddTimeout(context.ServiceProvider.GetRequiredService<IOptions<BankOptions>>().Value.Patience));
}
