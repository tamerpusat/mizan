using Mizan.Banking.Application.Payouts;
using Mizan.Banking.Domain.Payouts;
using Mizan.Database;

namespace Mizan.Banking.Persistence;

internal sealed class PayoutQueue(DbSession session) : IPayoutQueue
{
    public async Task<QueuedPayout?> ClaimNextAsync(
        DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken)
    {
        var next = await session.QuerySingleOrDefaultAsync<QueuedRow>(
            Sql.Payouts.ClaimNext, new { Now = now, Until = until }, cancellationToken);

        return next is null
            ? null
            : new QueuedPayout(
                new TransferOrder(next.Id, next.Amount, next.Currency, next.Iban, next.RecipientName), next.TraceParent);
    }

    private sealed record QueuedRow(
        Guid Id, decimal Amount, string Currency, string Iban, string RecipientName, string? TraceParent);
}
