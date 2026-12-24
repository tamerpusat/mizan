namespace Mizan.Application.Abstractions.Persistence;

public interface IOutboxProcessor
{
    /// <summary>Hands one waiting event to its handlers.</summary>
    /// <returns>False if there was nothing to do.</returns>
    Task<bool> ProcessNextAsync(CancellationToken cancellationToken);
}
