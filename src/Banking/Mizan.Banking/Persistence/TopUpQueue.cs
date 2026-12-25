using Mizan.Banking.Application.TopUps;
using Mizan.Database;

namespace Mizan.Banking.Persistence;

internal sealed class TopUpQueue(DbSession session) : ITopUpQueue
{
    public Task<QueuedTopUp?> ClaimNextAsync(
        DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken) =>
        session.QuerySingleOrDefaultAsync<QueuedTopUp>(
            Sql.TopUps.ClaimNext, new { Now = now, Until = until }, cancellationToken);
}
