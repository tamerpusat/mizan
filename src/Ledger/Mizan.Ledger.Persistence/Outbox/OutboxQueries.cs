using Mizan.Database;
using Mizan.Ledger.Application.Abstractions.Persistence;

namespace Mizan.Ledger.Persistence.Outbox;

internal sealed class OutboxQueries(DbSession session) : IOutboxQueries
{
    public Task<OutboxBacklog> GetBacklogAsync(CancellationToken cancellationToken) =>
        session.QuerySingleAsync<OutboxBacklog>(Sql.Outbox.GetBacklog, new { }, cancellationToken);
}
