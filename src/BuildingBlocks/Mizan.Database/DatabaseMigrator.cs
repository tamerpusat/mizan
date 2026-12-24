using System.Reflection;
using Dapper;
using DbUp;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Mizan.Database;

/// <summary>Brings the database schema up to date by running the scripts that have not run yet.</summary>
public sealed class DatabaseMigrator(
    string connectionString, IEnumerable<MigrationScripts> scripts, ILogger<DatabaseMigrator> logger)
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
            .WithScriptsEmbeddedInAssemblies(
                [.. scripts.Select(source => source.Assembly)],
                name => name.Contains(".Migrations.", StringComparison.Ordinal))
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

/// <summary>An assembly that builds a part of the database, with the scripts in its folder "Migrations".</summary>
public sealed record MigrationScripts(Assembly Assembly);
