using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Transactions;

public sealed record MoneyDeposited(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid TransactionId,
    Guid WalletId,
    decimal Amount,
    string Currency) : IDomainEvent;

public sealed record MoneyTransferred(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid TransactionId,
    Guid SourceWalletId,
    Guid DestinationWalletId,
    decimal Amount,
    string Currency) : IDomainEvent;

public sealed record TransactionReversed(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid TransactionId,
    Guid OriginalTransactionId) : IDomainEvent;
