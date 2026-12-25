using Mizan.UseCases;

namespace Mizan.Ledger.Application.Operations.GetTrialBalance;

/// <summary>
/// The report the project is named after ("mizan" is Turkish for trial balance). It recalculates
/// everything from the ledger entries and compares that with the balances customers see.
/// </summary>
public sealed record GetTrialBalanceQuery : IQuery<TrialBalance>;

public sealed record TrialBalance(IReadOnlyList<TrialBalanceLine> Lines, DateTimeOffset CalculatedAt)
{
    public bool IsBalanced => Lines.All(line => line.IsBalanced);
}

/// <param name="TotalDebits">Everything that left an account.</param>
/// <param name="TotalCredits">Everything that entered an account.</param>
/// <param name="InTransit">What has been withdrawn, and has not been paid out by the bank yet.</param>
/// <param name="MismatchedWallets">Wallets whose stored balance differs from the sum of their entries.</param>
public sealed record TrialBalanceLine(
    string Currency,
    decimal TotalDebits,
    decimal TotalCredits,
    decimal WalletBalances,
    decimal InTransit,
    long WalletCount,
    long MismatchedWallets)
{
    public decimal Difference => TotalCredits - TotalDebits;

    public bool IsBalanced => Difference == 0 && MismatchedWallets == 0;
}
