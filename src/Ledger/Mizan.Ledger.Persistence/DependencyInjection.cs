using Microsoft.Extensions.DependencyInjection;
using Mizan.Database;
using Mizan.Ledger.Application.Abstractions.Persistence;
using Mizan.Ledger.Application.Notifications;
using Mizan.Ledger.Application.Operations;
using Mizan.Ledger.Application.Wallets;
using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Users;
using Mizan.Ledger.Domain.Wallets;
using Mizan.Ledger.Persistence.Outbox;
using Mizan.Ledger.Persistence.Repositories;
using Mizan.UseCases;

namespace Mizan.Ledger.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString)
    {
        services.AddDatabase("ledger", connectionString);
        services.AddMigrationsFrom(typeof(DependencyInjection).Assembly);

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IWalletRepository, WalletRepository>();
        services.AddScoped<ILedgerRepository, LedgerRepository>();
        services.AddScoped<IIdempotencyStore, IdempotencyStore>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IWalletQueries, WalletQueries>();
        services.AddScoped<IOperationsQueries, OperationsQueries>();

        services.AddSingleton<OutboxMetrics>();
        services.AddSingleton<OutboxSignal>();
        services.AddSingleton<IOutboxSignal>(provider => provider.GetRequiredService<OutboxSignal>());
        services.AddScoped<OutboxWriter>();
        services.AddScoped<IOutboxProcessor, OutboxProcessor>();
        services.AddScoped<IOutboxQueries, OutboxQueries>();

        return services;
    }
}
