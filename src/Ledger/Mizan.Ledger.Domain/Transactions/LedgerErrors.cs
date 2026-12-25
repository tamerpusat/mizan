using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Transactions;

public static class LedgerErrors
{
    public static readonly Error SameWallet =
        Error.BusinessRule("Transfer.SameWallet", "You cannot transfer money to the same wallet.");

    public static readonly Error CurrencyMismatch =
        Error.BusinessRule("Transfer.CurrencyMismatch", "The recipient's wallet is in a different currency.");

    public static readonly Error RecipientNotFound =
        Error.NotFound("Transfer.RecipientNotFound", "No wallet has this number.");

    public static readonly Error RecipientCannotReceive =
        Error.BusinessRule("Transfer.RecipientCannotReceive", "The recipient cannot receive money right now.");

    public static readonly Error TransactionNotFound =
        Error.NotFound("Ledger.TransactionNotFound", "The transaction was not found.");

    public static readonly Error AlreadyReversed =
        Error.Conflict("Ledger.AlreadyReversed", "This transaction has already been reversed.");

    public static readonly Error CannotReverseReversal =
        Error.BusinessRule("Ledger.CannotReverseReversal", "A reversal cannot itself be reversed.");

    public static readonly Error CannotReverseWithdrawal =
        Error.BusinessRule("Ledger.CannotReverseWithdrawal", "Only the bank can say what becomes of a withdrawal.");

    public static readonly Error InvalidIban =
        Error.Validation("Withdrawal.InvalidIban", "This is not a valid IBAN. Check it for typing mistakes.");

    public static Error DailyLimitExceeded(Money limit) =>
        Error.BusinessRule("Transfer.DailyLimitExceeded", $"This would exceed your daily transfer limit of {limit}.");
}
