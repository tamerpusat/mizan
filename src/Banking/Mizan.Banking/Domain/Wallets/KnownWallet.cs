using Mizan.SharedKernel;

namespace Mizan.Banking.Domain.Wallets;

/// <summary>What has to be known here about a wallet. The wallet itself is in the ledger.</summary>
internal sealed record KnownWallet(Guid Id, Guid OwnerId, Currency Currency, bool IsFrozen);
