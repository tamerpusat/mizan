namespace Mizan.Application.Abstractions.Persistence;

public interface IIdempotencyStore
{
    /// <summary>
    /// Claims the key for the current transaction. If another transaction holds the same key, this waits
    /// until that one has finished.
    /// </summary>
    /// <returns>False if the key was already used by a transaction that committed.</returns>
    Task<bool> TryReserveAsync(
        Guid userId, string key, string fingerprint, CancellationToken cancellationToken);

    Task<StoredResponse> GetAsync(Guid userId, string key, CancellationToken cancellationToken);

    Task SaveResponseAsync(Guid userId, string key, string response, CancellationToken cancellationToken);
}

/// <param name="Fingerprint">Hash of the request that first used the key.</param>
/// <param name="Response">The response to that request, as JSON.</param>
public sealed record StoredResponse(string Fingerprint, string Response);
