using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Wallets;
using Mizan.SharedKernel;
using Mizan.UseCases.Messaging;

namespace Mizan.Ledger.Application.Messages;

/// <summary>Books money that a customer has paid at the bank.</summary>
internal sealed class DepositMoneyHandler(IWalletRepository wallets, ILedgerRepository ledger, TimeProvider clock)
    : IMessageHandler<DepositMoneyMessage>
{
    public async Task HandleAsync(
        DepositMoneyMessage message, MessageContext context, CancellationToken cancellationToken)
    {
        var wallet = (await wallets.GetForUpdateAsync([message.WalletId], cancellationToken)).SingleOrDefault()
            ?? throw new InvalidOperationException($"The ledger knows of no wallet {message.WalletId}.");

        // Nobody else can book it between this question and the answer, because the wallet is locked.
        if (await ledger.GetAsync(message.TopUpId, cancellationToken) is not null)
        {
            return;
        }

        var amount = Money.Of(message.Amount, Currency.FromCode(message.Currency).Value);
        var accounts = await ledger.GetHouseAccountsAsync(amount.Currency, cancellationToken);
        var deposit = LedgerTransaction.Deposit(
            message.TopUpId, accounts.Settlement, wallet, amount, clock.GetUtcNow());

        await ledger.AddAsync(deposit, cancellationToken);
        await wallets.UpdateAsync(wallet, cancellationToken);
    }
}
