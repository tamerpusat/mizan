using Mizan.Ledger.Domain.Wallets;
using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Transactions;

public sealed record MoneyDeposited(
    Guid EventId, DateTimeOffset OccurredAt, Guid TransactionId, Money Amount, WalletIdentity To) : IDomainEvent;

public sealed record MoneyTransferred(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid TransactionId,
    Money Amount,
    WalletIdentity From,
    WalletIdentity To) : IDomainEvent;

/// <param name="From">Who had to give the money back.</param>
/// <param name="To">Who has got it back. Null if it was a deposit: then it has left the system again.</param>
public sealed record TransactionReversed(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid TransactionId,
    Guid OriginalTransactionId,
    Money Amount,
    WalletIdentity From,
    WalletIdentity? To) : IDomainEvent;
