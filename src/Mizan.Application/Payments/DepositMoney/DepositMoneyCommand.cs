using Mizan.Application.Abstractions.Messaging;

namespace Mizan.Application.Payments.DepositMoney;

public sealed record DepositMoneyCommand(Guid WalletId, decimal Amount, string IdempotencyKey)
    : IIdempotentCommand<TransactionReceipt>;
