using System.Diagnostics;
using Mizan.Banking.Application.Messages;
using Mizan.Banking.Domain.Payouts;
using Mizan.Database;

namespace Mizan.Banking.Persistence;

internal sealed class PayoutRepository(DbSession session, CommandPublisher commands) : IPayoutRepository
{
    public Task AddAsync(Payout payout, CancellationToken cancellationToken)
    {
        session.Enqueue(
            Sql.Payouts.Insert,
            new
            {
                payout.Id,
                payout.Order.Amount,
                payout.Order.Currency,
                payout.Order.Iban,
                payout.Order.RecipientName,
                payout.RequestedAt,
                Status = payout.Status.ToString(),
                payout.Unanswered,
                payout.NextStepAt,
                TraceParent = Activity.Current?.Id,
            });
        return Task.CompletedTask;
    }

    public async Task<Payout?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        (await session.QuerySingleOrDefaultAsync<PayoutRow>(
            Sql.Payouts.GetForUpdate, new { Id = id }, cancellationToken))
        ?.ToPayout();

    public Task UpdateAsync(Payout payout, CancellationToken cancellationToken)
    {
        session.Enqueue(
            Sql.Payouts.Update,
            new
            {
                payout.Id,
                Status = payout.Status.ToString(),
                Reason = payout.Reason?.ToString(),
                payout.Unanswered,
                payout.NextStepAt,
                payout.FinishedAt,
            });
        commands.Publish(payout);
        return Task.CompletedTask;
    }

    private sealed record PayoutRow(
        Guid Id,
        decimal Amount,
        string Currency,
        string Iban,
        string RecipientName,
        DateTimeOffset RequestedAt,
        PayoutStatus Status,
        RejectionReason? Reason,
        int Unanswered,
        DateTimeOffset? NextStepAt,
        DateTimeOffset? FinishedAt)
    {
        public Payout ToPayout() => Payout.Restore(
            new TransferOrder(Id, Amount, Currency, Iban, RecipientName),
            RequestedAt,
            Status,
            Reason,
            Unanswered,
            NextStepAt,
            FinishedAt);
    }
}
