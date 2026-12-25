using Mizan.Banking.Application.Messages;
using Mizan.Banking.Application.Payouts;
using Mizan.Banking.Domain.Payouts;
using Mizan.Database;

namespace Mizan.Banking.Persistence;

internal static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString) =>
        services
            .AddDatabase("banking", connectionString)
            .AddMigrationsFrom(typeof(DependencyInjection).Assembly)
            .AddScoped<CommandPublisher>()
            .AddScoped<IPayoutRepository, PayoutRepository>()
            .AddScoped<IPayoutQueue, PayoutQueue>()
            .AddHostedService<PayoutMonitor>();
}
