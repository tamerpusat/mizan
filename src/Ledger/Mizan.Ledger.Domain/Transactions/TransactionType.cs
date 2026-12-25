namespace Mizan.Ledger.Domain.Transactions;

public enum TransactionType
{
    /// <summary>Money comes from the bank into a wallet.</summary>
    Deposit,

    /// <summary>Money goes from one wallet to another.</summary>
    Transfer,

    /// <summary>Somebody undoes a deposit or a transfer.</summary>
    Reversal,

    /// <summary>Money leaves a wallet, to be paid out by the bank.</summary>
    Withdrawal,

    /// <summary>The bank has paid out what was withdrawn.</summary>
    Payout,

    /// <summary>The bank could not pay it out, so it goes back to the wallet.</summary>
    Return,
}
