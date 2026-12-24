namespace Mizan.Risk.Domain.Wallets;

/// <summary>Money that a customer has sent to another one.</summary>
internal sealed record Transfer(
    Guid TransactionId, decimal Amount, string Currency, KnownWallet From, KnownWallet To, DateTimeOffset OccurredAt);

/// <summary>What an operator has to know about a wallet to look into it.</summary>
internal sealed record KnownWallet(Guid Id, string Number, string OwnerName);
