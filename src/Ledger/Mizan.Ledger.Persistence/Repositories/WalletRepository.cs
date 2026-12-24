using Mizan.Database;
using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Wallets;

namespace Mizan.Ledger.Persistence.Repositories;

internal sealed class WalletRepository(DbSession session) : IWalletRepository
{
    public async Task<bool> TryAddAsync(Wallet wallet, CancellationToken cancellationToken)
    {
        var inserted = await session.ExecuteAsync(
            Sql.Wallets.Insert,
            new
            {
                wallet.Id,
                Currency = wallet.Currency.Code,
                wallet.OpenedAt,
                wallet.OwnerId,
                Number = wallet.Number.Value,
                Balance = wallet.Balance.Amount,
                DailyTransferLimit = wallet.DailyTransferLimit.Amount,
                Status = wallet.Status.ToString(),
            },
            cancellationToken);

        return inserted == 1;
    }

    public Task<Guid?> FindIdAsync(WalletNumber number, CancellationToken cancellationToken) =>
        session.QuerySingleOrDefaultAsync<Guid?>(
            Sql.Wallets.FindIdByNumber, new { Number = number.Value }, cancellationToken);

    public async Task<IReadOnlyList<Wallet>> GetForUpdateAsync(
        IReadOnlyCollection<Guid> walletIds, CancellationToken cancellationToken)
    {
        var rows = await session.QueryAsync<WalletRow>(
            Sql.Wallets.GetForUpdate, new { Ids = walletIds.ToArray() }, cancellationToken);

        return [.. rows.Select(row => row.ToWallet())];
    }

    public Task UpdateAsync(Wallet wallet, CancellationToken cancellationToken)
    {
        session.Enqueue(
            Sql.Wallets.Update,
            new { wallet.Id, Balance = wallet.Balance.Amount, Status = wallet.Status.ToString() });
        return Task.CompletedTask;
    }

    private sealed record WalletRow(
        Guid Id,
        string Number,
        Guid OwnerId,
        string Currency,
        decimal Balance,
        decimal DailyTransferLimit,
        WalletStatus Status,
        DateTimeOffset OpenedAt)
    {
        public Wallet ToWallet()
        {
            var currency = Domain.Transactions.Currency.FromCode(Currency).Value;
            return Wallet.Restore(
                Id,
                WalletNumber.Parse(Number).Value,
                OwnerId,
                Money.Of(Balance, currency),
                Money.Of(DailyTransferLimit, currency),
                Status,
                OpenedAt);
        }
    }
}
