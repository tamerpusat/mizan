using System.Diagnostics;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Mizan.UseCases;
using Npgsql;

namespace Mizan.Database;

public static class DependencyInjection
{
    /// <param name="services">The services of the application.</param>
    /// <param name="name">Under which name the connections are reported.</param>
    /// <param name="connectionString">Where the database is, and who asks.</param>
    public static IServiceCollection AddDatabase(this IServiceCollection services, string name, string connectionString)
    {
        DapperConfiguration.Apply();

        services.AddSingleton(_ => CreateDataSource(name, connectionString));
        services.AddSingleton(provider => new DatabaseMigrator(
            connectionString,
            provider.GetServices<MigrationScripts>(),
            provider.GetRequiredService<ILogger<DatabaseMigrator>>()));

        // One session per request: the unit of work and all repositories have to share a transaction.
        services.AddScoped<DbSession>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<DbSession>());

        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

        return services;
    }

    public static IServiceCollection AddMigrationsFrom(this IServiceCollection services, Assembly assembly) =>
        services.AddSingleton(new MigrationScripts(assembly));

    private static NpgsqlDataSource CreateDataSource(string name, string connectionString)
    {
        var builder = new NpgsqlDataSourceBuilder(connectionString) { Name = name };

        // There are only a few different statements, and each of them looks up a few rows with an index. So it is enough
        // if every connection plans them once. When a statement has several joins, planning it takes longer than running
        // it. By itself, PostgreSQL would still do so every time, in the hope of a better plan for the very values.
        builder.ConnectionStringBuilder.MaxAutoPrepare = 100;
        builder.ConnectionStringBuilder.Options += " -c plan_cache_mode=force_generic_plan";

        // Nobody changes the settings of a connection, so there is nothing to undo before somebody else gets it.
        builder.ConnectionStringBuilder.NoResetOnClose = true;

        // The workers ask for new messages all the time. Without the filters, every time would be a trace of its own.
        builder.ConfigureTracing(tracing => tracing
            .ConfigureCommandFilter(_ => Activity.Current is not null)
            .ConfigureCommandSpanNameProvider(command => SqlFolder.NameOf(command.CommandText))
            .ConfigureBatchFilter(_ => Activity.Current is not null)
            .ConfigureBatchSpanNameProvider(NameOf));
        return builder.Build();
    }

    private static string NameOf(NpgsqlBatch batch) => string.Join(
        ", ",
        batch.BatchCommands.Cast<NpgsqlBatchCommand>().Select(command => SqlFolder.NameOf(command.CommandText)).Distinct());
}
