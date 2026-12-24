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

        // One session per request: the unit of work and all repositories have to share a transaction.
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
        services.AddSingleton<OutboxSignal>();
        services.AddSingleton<IOutboxSignal>(provider => provider.GetRequiredService<OutboxSignal>());
        services.AddScoped<OutboxWriter>();
        services.AddScoped<IOutboxProcessor, OutboxProcessor>();
        services.AddScoped<IOutboxQueries, OutboxQueries>();

        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

        return services;
    }

    private static NpgsqlDataSource CreateDataSource(string connectionString)
    {
        var builder = new NpgsqlDataSourceBuilder(connectionString) { Name = "mizan" };

        // There are only a few different statements. PostgreSQL plans them once per connection, and not every
        // time: planning a statement with several joins takes far longer than running it.
        builder.ConnectionStringBuilder.MaxAutoPrepare = 100;

        // The outbox asks for new events all the time. Without the filters, every time would be a trace of its own.
        builder.ConfigureTracing(tracing => tracing
            .ConfigureCommandFilter(_ => Activity.Current is not null)
            .ConfigureCommandSpanNameProvider(command => SqlFile.NameOf(command.CommandText))
            .ConfigureBatchFilter(_ => Activity.Current is not null)
            .ConfigureBatchSpanNameProvider(NameOf));
        return builder.Build();
    }

    private static string NameOf(NpgsqlBatch batch) => string.Join(
        ", ",
        batch.BatchCommands.Cast<NpgsqlBatchCommand>().Select(command => SqlFile.NameOf(command.CommandText)).Distinct());
}
