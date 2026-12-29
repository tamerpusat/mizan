using Mizan.UseCases;

namespace Mizan.Ledger.Application.Operations.CompareWithBank;

/// <summary>
/// The trial balance shows that the ledger agrees with itself. This shows whether it is also right: the money that it speaks
/// of has to be at the bank.
/// </summary>
public sealed record CompareWithBankQuery : IQuery<BankComparison>;

/// <param name="KnownUntil">How far the bank has told what it has booked. Null if it has not said anything yet.</param>
/// <param name="Accounts">What there is in all, for every currency.</param>
/// <param name="Differences">Where the two do not say the same. What nobody has explained yet comes first.</param>
public sealed record BankComparison(
    DateTimeOffset? KnownUntil,
    IReadOnlyList<BankAccountOverview> Accounts,
    IReadOnlyList<DifferenceOverview> Differences)
{
    public bool IsExplained => Differences.All(difference => difference.Note is not null);
}

/// <param name="AtBank">What the bank has booked in all.</param>
/// <param name="InLedger">What it should have booked, if you believe the ledger.</param>
public sealed record BankAccountOverview(string Currency, DateTimeOffset? KnownUntil, decimal AtBank, decimal InLedger)
{
    public decimal Difference => AtBank - InLedger;
}

/// <param name="Reference">The deposit or the withdrawal that it is about.</param>
/// <param name="Text">What the bank says about it.</param>
/// <param name="WalletNumber">Null if the ledger knows nothing about it.</param>
/// <param name="OwnerName">Null if the ledger knows nothing about it.</param>
/// <param name="IsMissingAtBank">Whether somebody can spend money that we do not have.</param>
/// <param name="Note">What somebody has found out about it. Null if nobody has looked at it yet.</param>
public sealed record DifferenceOverview(
    Guid Reference,
    string Currency,
    decimal AtBank,
    decimal InLedger,
    DateTimeOffset HappenedAt,
    string? Text,
    string? WalletNumber,
    string? OwnerName,
    bool IsMissingAtBank,
    string? Note);
