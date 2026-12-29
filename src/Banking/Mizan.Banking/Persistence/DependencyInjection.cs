using Mizan.Banking.Application.Messages;
using Mizan.Banking.Application.Payouts;
using Mizan.Banking.Application.Statements;
using Mizan.Banking.Application.TopUps;
using Mizan.Banking.Domain.Payouts;
using Mizan.Banking.Domain.Statements;
using Mizan.Banking.Domain.TopUps;
using Mizan.Banking.Domain.Wallets;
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
            .AddScoped<ITopUpRepository, TopUpRepository>()
            .AddScoped<ITopUpQueue, TopUpQueue>()
            .AddScoped<IWalletDirectory, WalletDirectory>()
            .AddScoped<IBankDays, BankDays>()
            .AddScoped<IStatementQueue, StatementQueue>()
            .AddHostedService<PayoutMonitor>();
}
