using System.Diagnostics;
using Mizan.Banking.Application.Messages;
using Mizan.Banking.Domain.TopUps;
using Mizan.Database;
using Mizan.SharedKernel;

namespace Mizan.Banking.Persistence;

internal sealed class TopUpRepository(DbSession session, CommandPublisher commands) : ITopUpRepository
{
    public Task AddAsync(TopUp topUp, CancellationToken cancellationToken)
    {
        session.Enqueue(
            Sql.TopUps.Insert,
            new
            {
                topUp.Id,
                topUp.WalletId,
                topUp.OwnerId,
                topUp.Amount.Amount,
                Currency = topUp.Amount.Currency.Code,
                topUp.StartedAt,
                Status = topUp.Status.ToString(),
                topUp.NextStepAt,
                TraceParent = Activity.Current?.Id,
            });
        return Task.CompletedTask;
    }

    public Task<TopUp?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        ReadAsync(Sql.TopUps.Get, id, cancellationToken);

    public Task<TopUp?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        ReadAsync(Sql.TopUps.GetForUpdate, id, cancellationToken);

    public Task UpdateAsync(TopUp topUp, CancellationToken cancellationToken)
    {
        session.Enqueue(
            Sql.TopUps.Update,
            new { topUp.Id, Status = topUp.Status.ToString(), topUp.NextStepAt, topUp.FinishedAt });
        commands.Publish(topUp);
        return Task.CompletedTask;
    }

    private async Task<TopUp?> ReadAsync(string sql, Guid id, CancellationToken cancellationToken) =>
        (await session.QuerySingleOrDefaultAsync<TopUpRow>(sql, new { Id = id }, cancellationToken))?.ToTopUp();

    private sealed record TopUpRow(
        Guid Id,
        Guid WalletId,
        Guid OwnerId,
        decimal Amount,
        string Currency,
        DateTimeOffset StartedAt,
        TopUpStatus Status,
        DateTimeOffset? NextStepAt,
        DateTimeOffset? FinishedAt)
    {
        public TopUp ToTopUp() => TopUp.Restore(
            Id,
            WalletId,
            OwnerId,
            Money.Of(Amount, SharedKernel.Currency.FromCode(Currency).Value),
            StartedAt,
            Status,
            NextStepAt,
            FinishedAt);
    }
}
