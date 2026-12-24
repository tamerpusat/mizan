namespace Mizan.Ledger.Domain.Wallets;

/// <summary>Which wallet something has happened to, and whose it is.</summary>
public sealed record WalletIdentity(Guid Id, WalletNumber Number, WalletOwner Owner);

public sealed record WalletOwner(Guid Id, string Name);
