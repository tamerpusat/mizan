using System.Diagnostics;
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

        services.AddSingleton(_ => CreateDataSource(connectionString));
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

        services.AddSingleton<OutboxMetrics>();
        services.AddScoped<OutboxWriter>();
        services.AddScoped<IOutboxProcessor, OutboxProcessor>();
        services.AddScoped<IOutboxQueries, OutboxQueries>();

        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

        return services;
    }

    private static NpgsqlDataSource CreateDataSource(string connectionString)
    {
        var builder = new NpgsqlDataSourceBuilder(connectionString) { Name = "mizan" };
        builder.ConfigureTracing(tracing => tracing
            // The outbox asks for new events all the time. Without this, every time would be a trace of its own.
            .ConfigureCommandFilter(_ => Activity.Current is not null)
            .ConfigureCommandSpanNameProvider(command => SqlFile.NameOf(command.CommandText)));
        return builder.Build();
    }
}
