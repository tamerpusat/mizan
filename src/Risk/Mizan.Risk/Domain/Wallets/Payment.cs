namespace Mizan.Risk.Domain.Wallets;

/// <summary>Money that a customer has sent.</summary>
/// <param name="TransactionId">Identifies it in the ledger.</param>
/// <param name="Amount">How much it is.</param>
/// <param name="Currency">The currency of all wallets that are involved.</param>
/// <param name="From">Where it was.</param>
/// <param name="To">Which other customer has got it. Null if it goes to an account at a bank.</param>
/// <param name="OccurredAt">When that was.</param>
internal sealed record Payment(
    Guid TransactionId, decimal Amount, string Currency, KnownWallet From, KnownWallet? To, DateTimeOffset OccurredAt);

/// <summary>What an operator has to know about a wallet to look into it.</summary>
internal sealed record KnownWallet(Guid Id, string Number, string OwnerName);
