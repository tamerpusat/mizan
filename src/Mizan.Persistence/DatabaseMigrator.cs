using Dapper;
using DbUp;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Mizan.Persistence;

/// <summary>Brings the database schema up to date by running the scripts that have not run yet.</summary>
public sealed class DatabaseMigrator(string connectionString, ILogger<DatabaseMigrator> logger)
{
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        // When several instances start together, one of them migrates while the others wait here.
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await connection.ExecuteAsync(
            new CommandDefinition(Sql.Migrations.AcquireLock, transaction: transaction, cancellationToken: cancellationToken));

        var result = DeployChanges.To
            .PostgresqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(
                typeof(DatabaseMigrator).Assembly,
                name => name.StartsWith("Mizan.Persistence.Migrations.", StringComparison.Ordinal))
            .WithTransactionPerScript()
            .WithVariablesDisabled()
            .LogTo(logger)
            .Build()
            .PerformUpgrade();

        if (!result.Successful)
        {
            throw new InvalidOperationException(
                $"Migration '{result.ErrorScript?.Name}' failed. The database is as it was before that script.",
                result.Error);
        }
    }
}
