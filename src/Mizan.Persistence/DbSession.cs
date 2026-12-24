using Dapper;
using Mizan.Application.Abstractions.Persistence;
using Npgsql;

namespace Mizan.Persistence;

/// <summary>
/// Runs the statements of a request. In a transaction all repositories share its connection. Otherwise every
/// statement borrows one and gives it back at once, so that nobody keeps a connection while doing something
/// else. Nothing else calls Dapper, so no statement can forget to pass the transaction or the cancellation token.
/// </summary>
internal sealed class DbSession(NpgsqlDataSource dataSource) : IUnitOfWork, IAsyncDisposable
{
    private DbTransactionScope? _transaction;

    private DbTransactionScope Transaction => _transaction
        ?? throw new InvalidOperationException("Without a transaction, nothing would ever send this statement.");

    IUnitOfWorkTransaction IUnitOfWork.Begin() => Begin();

    /// <summary>
    /// Uses READ COMMITTED, PostgreSQL's default. What has to be protected from concurrent changes is
    /// locked explicitly by the statement that reads it.
    /// </summary>
    public DbTransactionScope Begin()
    {
        if (_transaction is not null)
        {
            throw new InvalidOperationException("A transaction is already running. Commands must not send commands.");
        }

        return _transaction = new DbTransactionScope(dataSource, onDisposed: () => _transaction = null);
    }

    /// <summary>
    /// For statements whose result nobody waits for. They travel to the database together: before the next
    /// statement that has a result, or else with the commit. While a transaction holds locks, every trip that it
    /// saves is time that the others do not have to wait.
    /// </summary>
    public void Enqueue(string sql, object parameters) => Transaction.Enqueue(sql, parameters);

    /// <summary>For what must not happen if the transaction is rolled back.</summary>
    public void AfterCommit(Action action) => Transaction.AfterCommit(action);

    public Task<int> ExecuteAsync(string sql, object parameters, CancellationToken cancellationToken) =>
        RunAsync((connection, command) => connection.ExecuteAsync(command), sql, parameters, cancellationToken);

    public Task<IReadOnlyList<T>> QueryAsync<T>(
        string sql, object? parameters, CancellationToken cancellationToken) =>
        RunAsync<IReadOnlyList<T>>(
            async (connection, command) => (await connection.QueryAsync<T>(command)).AsList(),
            sql,
            parameters,
            cancellationToken);

    public Task<T?> QuerySingleOrDefaultAsync<T>(
        string sql, object parameters, CancellationToken cancellationToken) =>
        RunAsync(
            (connection, command) => connection.QuerySingleOrDefaultAsync<T>(command),
            sql,
            parameters,
            cancellationToken);

    public Task<T> QuerySingleAsync<T>(string sql, object parameters, CancellationToken cancellationToken) =>
        RunAsync((connection, command) => connection.QuerySingleAsync<T>(command), sql, parameters, cancellationToken);

    public ValueTask DisposeAsync() => _transaction?.DisposeAsync() ?? ValueTask.CompletedTask;

    private async Task<T> RunAsync<T>(
        Func<NpgsqlConnection, CommandDefinition, Task<T>> run,
        string sql,
        object? parameters,
        CancellationToken cancellationToken)
    {
        if (_transaction is not null)
        {
            var transaction = await _transaction.FlushAsync(cancellationToken);
            return await run(transaction.Connection!, Command(transaction));
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        return await run(connection, Command(transaction: null));

        CommandDefinition Command(NpgsqlTransaction? transaction) =>
            new(sql, parameters, transaction, cancellationToken: cancellationToken);
    }
}
