using Mizan.Database;
using Mizan.Risk.Domain.Wallets;

namespace Mizan.Risk.Persistence;

internal sealed class WalletRepository(DbSession session) : IWalletRepository
{
    public async Task<IReadOnlyList<WalletActivity>> RecordAsync(
        Payment payment, decimal largeAmount, decimal almostLargeAmount, CancellationToken cancellationToken)
    {
        KnownWallet[] wallets = payment.To is null ? [payment.From] : [payment.From, payment.To];
        Guid[] walletIds = [.. wallets.Select(wallet => wallet.Id)];

        session.Enqueue(
            Sql.Wallets.Hold,
            new
            {
                Ids = walletIds,
                Numbers = wallets.Select(wallet => wallet.Number).ToArray(),
                OwnerNames = wallets.Select(wallet => wallet.OwnerName).ToArray(),
                payment.Currency,
            });
        session.Enqueue(
            Sql.Movements.Insert,
            new
            {
                payment.TransactionId,
                SenderId = payment.From.Id,
                RecipientId = payment.To?.Id,
                payment.Amount,
                payment.OccurredAt,
            });
        session.Enqueue(Sql.Movements.ForgetOld, new { WalletIds = walletIds, payment.OccurredAt });

        var activities = await session.QueryAsync<ActivityRow>(
            Sql.Movements.GetActivity,
            new { WalletIds = walletIds, LargeAmount = largeAmount, AlmostLargeAmount = almostLargeAmount },
            cancellationToken);

        return [.. activities.Select(activity => activity.In(payment.Currency))];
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
