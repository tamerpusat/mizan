using System.Net.Http.Headers;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Mizan.Banking.Application;
using Mizan.Banking.Application.Payouts;
using Mizan.Banking.Application.Statements;
using Mizan.Banking.Application.TopUps;
using Mizan.Banking.Domain;
using OpenTelemetry.Metrics;
using Polly;

namespace Mizan.Banking.Infrastructure;

internal static class DependencyInjection
{
    /// <summary>Every payout has to be taken to the bank. Most of the others are settled by what it reports on its own.</summary>
    private const int PayoutsAtOnce = 4;
    private const int TopUpsAtOnce = 2;

    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddOptions<BankOptions>()
            .BindConfiguration(BankOptions.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton(provider =>
            new BankTiming(provider.GetRequiredService<IOptions<BankOptions>>().Value.AskAgainAfter));

        services.AddSingleton<WebhookSignature>();
        services.AddSingleton<IPaymentPage, PaymentPage>();
        services.AddBankClient();
        services.ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddMeter("System.Net.Http"));

        return services
            .AddDesk<PayoutDesk, PayoutWorker>(PayoutsAtOnce)
            .AddDesk<TopUpDesk, TopUpWorker>(TopUpsAtOnce)
            .AddDesk<StatementDesk, StatementWorker>(atOnce: 1);
    }

    private static IServiceCollection AddDesk<TDesk, TWorker>(this IServiceCollection services, int atOnce)
        where TDesk : class, IBankDesk
        where TWorker : DeskWorker<TDesk>
    {
        services.AddScoped<TDesk>();
        for (var i = 0; i < atOnce; i++)
        {
            // Not AddHostedService, which would ignore the second one.
            services.AddSingleton<IHostedService, TWorker>();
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
