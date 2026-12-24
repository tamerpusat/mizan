using Mizan.Application.Abstractions.Persistence;
using Npgsql;

namespace Mizan.Persistence;

/// <summary>A running transaction. Npgsql rolls it back when it is disposed without having been committed.</summary>
internal sealed class DbTransactionScope(NpgsqlTransaction inner, Action onDisposed) : IUnitOfWorkTransaction
{
    public NpgsqlTransaction Inner => inner;

    public Task CommitAsync(CancellationToken cancellationToken) => inner.CommitAsync(cancellationToken);

    /// <summary>Marks a point to which the transaction can return without losing its locks.</summary>
    public Task SetSavepointAsync(string name, CancellationToken cancellationToken) =>
        inner.SaveAsync(name, cancellationToken);

    public Task RollBackToSavepointAsync(string name, CancellationToken cancellationToken) =>
        inner.RollbackAsync(name, cancellationToken);

    public async ValueTask DisposeAsync()
    {
        onDisposed();
        await inner.DisposeAsync();
    }
}
