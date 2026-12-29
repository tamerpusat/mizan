using Mizan.Banking.Application.Statements;
using Mizan.Database;

namespace Mizan.Banking.Persistence;

internal sealed class StatementQueue(DbSession session) : IStatementQueue
{
    public Task<QueuedDay?> ClaimNextAsync(
        DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken) =>
        session.QuerySingleOrDefaultAsync<QueuedDay>(
            Sql.Statements.ClaimNext, new { Now = now, Until = until }, cancellationToken);

    public Task<IReadOnlyList<UnreportedPayment>> FindUnreportedAsync(
        IReadOnlyCollection<Guid> references, CancellationToken cancellationToken) =>
        session.QueryAsync<UnreportedPayment>(
            Sql.Statements.FindUnreported, new { References = references.ToArray() }, cancellationToken);
}
