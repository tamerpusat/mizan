using Mizan.Application.Abstractions.Messaging;
using Mizan.Application.Abstractions.Security;
using Mizan.Domain.Ledger;
using Mizan.Domain.Wallets;
using Mizan.SharedKernel;

namespace Mizan.Application.Payments.DepositMoney;

internal sealed class DepositMoneyHandler(
    IWalletRepository wallets, ILedgerRepository ledger, ICurrentUser currentUser, TimeProvider clock)
    : ICommandHandler<DepositMoneyCommand, TransactionReceipt>
{
    public async Task<Result<TransactionReceipt>> Handle(
        DepositMoneyCommand command, CancellationToken cancellationToken)
    {
        var wallet = (await wallets.GetForUpdateAsync([command.WalletId], cancellationToken)).SingleOrDefault();
        if (wallet is null || wallet.OwnerId != currentUser.Id)
        {
            return WalletErrors.NotFound;
        }

        var amount = Money.CreatePositive(command.Amount, wallet.Currency);
        if (amount.IsFailure)
        {
            return amount.Error;
        }

        var settlement = await ledger.GetSettlementAccountAsync(wallet.Currency, cancellationToken);
        var posted = LedgerTransaction.Deposit(settlement, wallet, amount.Value, currentUser.Id, clock.GetUtcNow());
        if (posted.IsFailure)
        {
            return posted.Error;
        }

        await ledger.AddAsync(posted.Value, cancellationToken);
        await wallets.UpdateAsync(wallet, cancellationToken);

        return TransactionReceipt.For(posted.Value);
    }
}
