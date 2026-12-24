using Mizan.Application.Abstractions.Persistence;

namespace Mizan.Persistence.Repositories;

internal sealed class IdempotencyStore(DbSession session) : IIdempotencyStore
{
    public async Task<bool> TryReserveAsync(
        Guid userId, string key, string fingerprint, CancellationToken cancellationToken)
    {
        var inserted = await session.ExecuteAsync(
            Sql.Idempotency.Reserve,
            new { UserId = userId, Key = key, Fingerprint = fingerprint },
            cancellationToken);

        return inserted == 1;
    }

    public Task<StoredResponse> GetAsync(Guid userId, string key, CancellationToken cancellationToken) =>
        session.QuerySingleAsync<StoredResponse>(
            Sql.Idempotency.Get, new { UserId = userId, Key = key }, cancellationToken);

    public Task SaveResponseAsync(Guid userId, string key, string response, CancellationToken cancellationToken) =>
        session.ExecuteAsync(
            Sql.Idempotency.SaveResponse,
            new { UserId = userId, Key = key, Response = response },
            cancellationToken);
}
