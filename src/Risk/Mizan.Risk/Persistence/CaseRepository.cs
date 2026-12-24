using Mizan.Database;
using Mizan.Risk.Application.Messages;
using Mizan.Risk.Domain.Cases;
using Mizan.Risk.Domain.Rules;

namespace Mizan.Risk.Persistence;

internal sealed class CaseRepository(DbSession session, CommandPublisher commands) : ICaseRepository
{
    public Task AddAsync(RiskCase opened, CancellationToken cancellationToken)
    {
        session.Enqueue(Sql.Cases.Insert, ParametersOf(opened));
        commands.Publish(opened);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(RiskCase changed, CancellationToken cancellationToken)
    {
        session.Enqueue(Sql.Cases.Update, ParametersOf(changed));
        if (changed.Status != CaseStatus.Open)
        {
            session.Enqueue(Sql.Movements.ForgetAll, new { changed.WalletId });
        }

        commands.Publish(changed);
        return Task.CompletedTask;
    }

    public async Task<RiskCase?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken)
    {
        // Two statements, although one could do both: that one would see the case as it was before it had to wait.
        session.Enqueue(Sql.Wallets.HoldForCase, new { CaseId = id });
        return (await session.QuerySingleOrDefaultAsync<CaseRow>(Sql.Cases.Get, new { Id = id }, cancellationToken))
            ?.ToCase();
    }

    public async Task<RiskCase?> FindOpenAsync(Guid walletId, CancellationToken cancellationToken) =>
        (await session.QuerySingleOrDefaultAsync<CaseRow>(
            Sql.Cases.FindOpen, new { WalletId = walletId }, cancellationToken))
        ?.ToCase();

    private static object ParametersOf(RiskCase suspicion) => new
    {
        suspicion.Id,
        suspicion.WalletId,
        Pattern = suspicion.Finding.Pattern.ToString(),
        suspicion.Finding.IsUrgent,
        suspicion.Finding.Received,
        suspicion.Finding.Sent,
        suspicion.Finding.Count,
        suspicion.OpenedAt,
        Status = suspicion.Status.ToString(),
        suspicion.DecidedBy,
        suspicion.DecidedAt,
    };

    private sealed record CaseRow(
        Guid Id,
        Guid WalletId,
        Pattern Pattern,
        bool IsUrgent,
        decimal? Received,
        decimal? Sent,
        int? Count,
        DateTimeOffset OpenedAt,
        CaseStatus Status,
        Guid? DecidedBy,
        DateTimeOffset? DecidedAt)
    {
        public RiskCase ToCase() => RiskCase.Restore(
            Id, WalletId, new Finding(Pattern, IsUrgent, Received, Sent, Count), OpenedAt, Status, DecidedBy, DecidedAt);
    }
}
