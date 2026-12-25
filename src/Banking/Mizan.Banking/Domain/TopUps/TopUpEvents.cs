using Mizan.SharedKernel;

namespace Mizan.Banking.Domain.TopUps;

internal sealed record TopUpPaid(
    Guid EventId, DateTimeOffset OccurredAt, Guid TopUpId, Guid WalletId, Money Amount) : IDomainEvent;
