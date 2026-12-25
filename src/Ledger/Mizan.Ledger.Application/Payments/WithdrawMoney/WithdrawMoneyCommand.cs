using Mizan.UseCases;

namespace Mizan.Ledger.Application.Payments.WithdrawMoney;

/// <param name="WalletId">The wallet that the money comes from.</param>
/// <param name="Amount">How much, in the currency of the wallet.</param>
/// <param name="Iban">The customer's own account at a bank.</param>
/// <param name="IdempotencyKey">Chosen by the client, once per intended withdrawal.</param>
public sealed record WithdrawMoneyCommand(Guid WalletId, decimal Amount, string Iban, string IdempotencyKey)
    : IIdempotentCommand<TransactionReceipt>;
