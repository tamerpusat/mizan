using Mizan.Ledger.Domain.Wallets;

namespace Mizan.Ledger.Application.Wallets;

public sealed record WalletSummary(
    Guid Id,
    string Number,
    string Currency,
    decimal Balance,
    decimal DailyTransferLimit,
    string Status,
    DateTimeOffset OpenedAt)
{
    internal static WalletSummary From(Wallet wallet) => new(
        wallet.Id,
        wallet.Number.Value,
        wallet.Currency.Code,
        wallet.Balance.Amount,
        wallet.DailyTransferLimit.Amount,
        wallet.Status.ToString(),
        wallet.OpenedAt);
}
