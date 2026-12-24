using Mizan.Database;
using Mizan.Risk.Domain.Wallets;

namespace Mizan.Risk.Persistence;

internal sealed class WalletRepository(DbSession session) : IWalletRepository
{
    public async Task<IReadOnlyList<WalletActivity>> RecordAsync(
        Transfer transfer, decimal largeAmount, decimal almostLargeAmount, CancellationToken cancellationToken)
    {
        Guid[] walletIds = [transfer.From.Id, transfer.To.Id];

        session.Enqueue(
            Sql.Wallets.HoldBoth,
            new
            {
                Ids = walletIds,
                Numbers = new[] { transfer.From.Number, transfer.To.Number },
                OwnerNames = new[] { transfer.From.OwnerName, transfer.To.OwnerName },
                transfer.Currency,
            });
        session.Enqueue(
            Sql.Movements.Insert,
            new
            {
                transfer.TransactionId,
                SenderId = transfer.From.Id,
                RecipientId = transfer.To.Id,
                transfer.Amount,
                transfer.OccurredAt,
            });
        session.Enqueue(Sql.Movements.ForgetOld, new { WalletIds = walletIds, transfer.OccurredAt });

        var activities = await session.QueryAsync<ActivityRow>(
            Sql.Movements.GetActivity,
            new { WalletIds = walletIds, LargeAmount = largeAmount, AlmostLargeAmount = almostLargeAmount },
            cancellationToken);

        return [.. activities.Select(activity => activity.In(transfer.Currency))];
    }

    private sealed record ActivityRow(
        Guid WalletId,
        decimal ReceivedInAnHour,
        decimal SentInAnHour,
        decimal ReceivedInADay,
        int SendersInADay,
        decimal SentAlmostLargeInADay,
        int AlmostLargePaymentsInADay)
    {
        public WalletActivity In(string currency) => new(
            WalletId,
            currency,
            ReceivedInAnHour,
            SentInAnHour,
            ReceivedInADay,
            SendersInADay,
            SentAlmostLargeInADay,
            AlmostLargePaymentsInADay);
    }
}
