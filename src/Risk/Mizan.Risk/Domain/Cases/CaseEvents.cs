using Mizan.SharedKernel;

namespace Mizan.Risk.Domain.Cases;

/// <summary>The wallet must not be used any more, because of this case.</summary>
internal sealed record WalletBlocked(Guid EventId, DateTimeOffset OccurredAt, Guid WalletId, Guid CaseId) : IDomainEvent;

/// <summary>This case is no reason any more to keep the wallet from being used.</summary>
internal sealed record WalletCleared(Guid EventId, DateTimeOffset OccurredAt, Guid WalletId, Guid CaseId) : IDomainEvent;
