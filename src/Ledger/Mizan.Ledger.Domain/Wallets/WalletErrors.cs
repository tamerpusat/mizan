using Mizan.Ledger.Domain.Transactions;
using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Wallets;

public static class WalletErrors
{
    public static readonly Error NotFound =
        Error.NotFound("Wallet.NotFound", "The wallet was not found.");

    public static readonly Error InvalidNumber =
        Error.Validation("Wallet.InvalidNumber", "This is not a valid wallet number. Check it for typing mistakes.");

    public static readonly Error InsufficientFunds =
        Error.BusinessRule("Wallet.InsufficientFunds", "There is not enough money in the wallet.");

    public static readonly Error Frozen =
        Error.BusinessRule("Wallet.Frozen", "The wallet is frozen. Contact support to use it again.");

    public static readonly Error AlreadyFrozen =
        Error.Conflict("Wallet.AlreadyFrozen", "The wallet is already frozen.");

    public static readonly Error NotFrozen =
        Error.Conflict("Wallet.NotFrozen", "The wallet is not frozen.");

    public static Error AlreadyOpened(Currency currency) =>
        Error.Conflict("Wallet.AlreadyOpened", $"You already have a {currency} wallet.");
}
