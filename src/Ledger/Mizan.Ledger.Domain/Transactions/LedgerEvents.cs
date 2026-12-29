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

/// <param name="TransactionId">The withdrawal. The two events below say what has become of it.</param>
/// <param name="Iban">Where the money has to go.</param>
public sealed record WithdrawalRequested(
    Guid EventId, DateTimeOffset OccurredAt, Guid TransactionId, Money Amount, WalletIdentity From, Iban Iban) : IDomainEvent;

public sealed record WithdrawalCompleted(
    Guid EventId, DateTimeOffset OccurredAt, Guid TransactionId, Money Amount, WalletIdentity From) : IDomainEvent;

/// <param name="Reason">Why the bank could not pay the money out.</param>
public sealed record WithdrawalReturned(
    Guid EventId, DateTimeOffset OccurredAt, Guid TransactionId, Money Amount, WalletIdentity From, string Reason) : IDomainEvent;

/// <param name="From">Out of which wallet the money was taken again, because the bank does not have it.</param>
public sealed record DepositTakenBack(
    Guid EventId, DateTimeOffset OccurredAt, Guid TransactionId, Money Amount, WalletIdentity From) : IDomainEvent;

/// <param name="From">Who had to give the money back.</param>
/// <param name="To">Who has got it back.</param>
public sealed record TransactionReversed(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid TransactionId,
    Guid OriginalTransactionId,
    Money Amount,
    WalletIdentity From,
    WalletIdentity To) : IDomainEvent;
