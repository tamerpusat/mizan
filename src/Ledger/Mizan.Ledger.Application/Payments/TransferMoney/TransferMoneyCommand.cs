using Mizan.UseCases;

namespace Mizan.Ledger.Application.Payments.TransferMoney;

public sealed record TransferMoneyCommand(
    Guid SourceWalletId,
    string DestinationWalletNumber,
    decimal Amount,
    string? Description,
    string IdempotencyKey) : IIdempotentCommand<TransactionReceipt>;
