using Mizan.Database;
using Mizan.Risk.Application.GetOpenCases;

namespace Mizan.Risk.Persistence;

internal sealed class CaseQueries(DbSession session) : ICaseQueries
{
    public Task<IReadOnlyList<CaseOverview>> GetOpenAsync(int limit, CancellationToken cancellationToken) =>
        session.QueryAsync<CaseOverview>(Sql.Cases.GetOpen, new { Limit = limit }, cancellationToken);
}
