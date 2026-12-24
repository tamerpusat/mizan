using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Mizan.Application.Abstractions.Persistence;
using Mizan.Application.Notifications;
using Mizan.Application.Operations;
using Mizan.Application.Wallets;
using Mizan.Domain.Ledger;
using Mizan.Domain.Users;
using Mizan.Domain.Wallets;
using Mizan.Persistence.Outbox;
using Mizan.Persistence.Repositories;
using Npgsql;

namespace Mizan.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString)
    {
        DapperConfiguration.Apply();

        services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
        services.AddSingleton(provider => new DatabaseMigrator(
            connectionString, provider.GetRequiredService<ILogger<DatabaseMigrator>>()));

        // One session per request: the unit of work and all repositories have to share a connection.
        services.AddScoped<DbSession>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<DbSession>());

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IWalletRepository, WalletRepository>();
        services.AddScoped<ILedgerRepository, LedgerRepository>();
        services.AddScoped<IIdempotencyStore, IdempotencyStore>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IWalletQueries, WalletQueries>();
        services.AddScoped<IOperationsQueries, OperationsQueries>();

        services.AddScoped<OutboxWriter>();
        services.AddScoped<IOutboxProcessor, OutboxProcessor>();

        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

        return services;
    }
}
