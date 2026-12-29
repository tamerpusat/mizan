using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Bank;

/// <summary>Something about which the bank and the ledger do not say the same.</summary>
/// <param name="Reference">The deposit or the withdrawal that it is about.</param>
/// <param name="AtBank">What the bank has booked in all.</param>
/// <param name="InLedger">What the ledger has booked in all.</param>
public sealed record BankDifference(Guid Reference, Money AtBank, Money InLedger)
{
    /// <summary>
    /// Somebody can spend money that we do not have: it has never come, or it was taken back from the bank afterwards.
    /// </summary>
    public bool IsMissingAtBank => AtBank.Amount == 0 && InLedger.Amount > 0;
}

/// <summary>What somebody has found out about it. If the amounts change later, somebody has to look again.</summary>
public sealed record Explanation(BankDifference Difference, string Note, Guid ExplainedBy, DateTimeOffset ExplainedAt);
