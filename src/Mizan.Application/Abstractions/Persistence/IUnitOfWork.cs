namespace Mizan.Application.Abstractions.Persistence;

public interface IUnitOfWork
{
    /// <summary>
    /// Costs nothing yet. The connection is opened by the first statement, so a command can calculate first
    /// without keeping one from the others.
    /// </summary>
    IUnitOfWorkTransaction Begin();
}

/// <summary>Disposing without committing rolls everything back.</summary>
public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
}
