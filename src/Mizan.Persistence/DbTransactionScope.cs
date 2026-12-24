using System.Reflection;
using Mizan.Application.Abstractions.Persistence;
using Npgsql;

namespace Mizan.Persistence;

/// <summary>A running transaction. It is rolled back when it is disposed without having been committed.</summary>
internal sealed class DbTransactionScope(NpgsqlDataSource dataSource, Action onDisposed) : IUnitOfWorkTransaction
{
    private readonly List<NpgsqlBatchCommand> _queue = [];
    private NpgsqlConnection? _connection;
    private NpgsqlTransaction? _inner;
    private Action? _afterCommit;

    public void Enqueue(string sql, object parameters)
    {
        var command = new NpgsqlBatchCommand(sql);
        foreach (var property in parameters.GetType().GetProperties())
        {
            command.Parameters.Add(ToParameter(property, parameters));
        }

        _queue.Add(command);
    }

    public void AfterCommit(Action action) => _afterCommit += action;

    /// <summary>Begins if this is the first statement, and sends what is in the queue.</summary>
    public async Task<NpgsqlTransaction> FlushAsync(CancellationToken cancellationToken)
    {
        _connection ??= await dataSource.OpenConnectionAsync(cancellationToken);
        _inner ??= await _connection.BeginTransactionAsync(cancellationToken);

        if (_queue.Count > 0)
        {
            await using var batch = new NpgsqlBatch(_connection, _inner);
            _queue.ForEach(batch.BatchCommands.Add);
            _queue.Clear();
            await batch.ExecuteNonQueryAsync(cancellationToken);
        }

        return _inner;
    }

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        var inner = await FlushAsync(cancellationToken);
        await inner.CommitAsync(cancellationToken);
        _afterCommit?.Invoke();
    }

    /// <summary>Marks a point to which the transaction can return without losing its locks.</summary>
    public async Task SetSavepointAsync(string name, CancellationToken cancellationToken)
    {
        var inner = await FlushAsync(cancellationToken);
        await inner.SaveAsync(name, cancellationToken);
    }

    public async Task RollBackToSavepointAsync(string name, CancellationToken cancellationToken)
    {
        _queue.Clear();
        await _inner!.RollbackAsync(name, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        onDisposed();

        if (_inner is not null)
        {
            await _inner.DisposeAsync();
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
    }

    /// <summary>
    /// The parameter has the type of the property even when there is no value. Otherwise PostgreSQL would plan
    /// the statement anew every time that something optional is missing.
    /// </summary>
    private static NpgsqlParameter ToParameter(PropertyInfo property, object parameters)
    {
        var type = typeof(NpgsqlParameter<>).MakeGenericType(property.PropertyType);
        var parameter = (NpgsqlParameter)Activator.CreateInstance(type)!;
        parameter.ParameterName = property.Name;
        parameter.Value = property.GetValue(parameters);
        return parameter;
    }
}
