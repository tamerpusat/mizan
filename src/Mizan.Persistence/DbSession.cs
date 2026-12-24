using Dapper;
using Mizan.Application.Abstractions.Persistence;
using Npgsql;

namespace Mizan.Persistence;

/// <summary>
/// The one database connection of a request. All repositories share it, which is what puts their
/// statements into the same transaction. Nothing else calls Dapper, so no statement can forget to pass
/// the transaction or the cancellation token.
/// </summary>
internal sealed class DbSession(NpgsqlDataSource dataSource) : IUnitOfWork, IAsyncDisposable
{
    private NpgsqlConnection? _connection;
    private DbTransactionScope? _transaction;

    async Task<IUnitOfWorkTransaction> IUnitOfWork.BeginAsync(CancellationToken cancellationToken) =>
        await BeginAsync(cancellationToken);

    /// <summary>
    /// Uses READ COMMITTED, PostgreSQL's default. What has to be protected from concurrent changes is
    /// locked explicitly by the statement that reads it.
    /// </summary>
    public async Task<DbTransactionScope> BeginAsync(CancellationToken cancellationToken)
    {
        if (_transaction is not null)
        {
            throw new InvalidOperationException("A transaction is already running. Commands must not send commands.");
        }

        var connection = await OpenAsync(cancellationToken);
        _transaction = new DbTransactionScope(
            await connection.BeginTransactionAsync(cancellationToken), onDisposed: () => _transaction = null);
        return _transaction;
    }

    public async Task<int> ExecuteAsync(string sql, object parameters, CancellationToken cancellationToken)
    {
        var connection = await OpenAsync(cancellationToken);
        return await connection.ExecuteAsync(Command(sql, parameters, cancellationToken));
    }

    public async Task<IReadOnlyList<T>> QueryAsync<T>(
        string sql, object? parameters, CancellationToken cancellationToken)
    {
        var connection = await OpenAsync(cancellationToken);
        return (await connection.QueryAsync<T>(Command(sql, parameters, cancellationToken))).AsList();
    }

    public async Task<T?> QuerySingleOrDefaultAsync<T>(
        string sql, object parameters, CancellationToken cancellationToken)
    {
        var connection = await OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<T>(Command(sql, parameters, cancellationToken));
    }

    public async Task<T> QuerySingleAsync<T>(string sql, object parameters, CancellationToken cancellationToken)
    {
        var connection = await OpenAsync(cancellationToken);
        return await connection.QuerySingleAsync<T>(Command(sql, parameters, cancellationToken));
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            await _transaction.DisposeAsync();
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
    }

    private CommandDefinition Command(string sql, object? parameters, CancellationToken cancellationToken) =>
        new(sql, parameters, _transaction?.Inner, cancellationToken: cancellationToken);

    private async Task<NpgsqlConnection> OpenAsync(CancellationToken cancellationToken) =>
        _connection ??= await dataSource.OpenConnectionAsync(cancellationToken);
}
