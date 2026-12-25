using Mizan.SharedKernel;

namespace Mizan.Banking.Domain.Payouts;

internal sealed record PayoutCompleted(Guid EventId, DateTimeOffset OccurredAt, Guid PayoutId) : IDomainEvent;

internal sealed record PayoutRejected(Guid EventId, DateTimeOffset OccurredAt, Guid PayoutId, RejectionReason Reason) : IDomainEvent;
