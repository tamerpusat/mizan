using Mizan.UseCases;

namespace Mizan.Ledger.Application.Payments.DepositMoney;

public sealed record DepositMoneyCommand(Guid WalletId, decimal Amount, string IdempotencyKey)
    : IIdempotentCommand<TransactionReceipt>;
