using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Wallets;

public sealed record WalletOpened(
    Guid EventId, DateTimeOffset OccurredAt, WalletIdentity Wallet, Currency Currency) : IDomainEvent;

public sealed record WalletFrozen(
    Guid EventId, DateTimeOffset OccurredAt, WalletIdentity Wallet, Currency Currency) : IDomainEvent;

public sealed record WalletUnfrozen(
    Guid EventId, DateTimeOffset OccurredAt, WalletIdentity Wallet, Currency Currency) : IDomainEvent;
