namespace Mizan.Ledger.Domain.Wallets;

/// <summary>What the risk service wants to happen to a wallet.</summary>
/// <param name="CaseId">What it is working on. Only the case that has frozen a wallet can undo it.</param>
/// <param name="IsToFreeze">Whether the wallet has to be frozen, or can be used again.</param>
/// <param name="MadeAt">When it made up its mind.</param>
public sealed record RiskRequest(Guid CaseId, bool IsToFreeze, DateTimeOffset MadeAt);
