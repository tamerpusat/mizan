using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Wallets;
using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Ledger.Application.Payments.DepositMoney;

internal sealed class DepositMoneyHandler(
    IWalletRepository wallets, ILedgerRepository ledger, ICurrentUser currentUser, TimeProvider clock)
    : ICommandHandler<DepositMoneyCommand, TransactionReceipt>
{
    public async Task<Result<TransactionReceipt>> Handle(
        DepositMoneyCommand command, CancellationToken cancellationToken)
    {
        var wallet = (await wallets.GetForUpdateAsync([command.WalletId], cancellationToken)).SingleOrDefault();
        if (wallet is null || wallet.Owner.Id != currentUser.Id)
        {
            return WalletErrors.NotFound;
        }

        var amount = Money.CreatePositive(command.Amount, wallet.Currency);
        if (amount.IsFailure)
        {
            return amount.Error;
        }

        var accounts = await ledger.GetHouseAccountsAsync(wallet.Currency, cancellationToken);
        var posted = LedgerTransaction.Deposit(
            accounts.Settlement, wallet, amount.Value, currentUser.Id, clock.GetUtcNow());
        if (posted.IsFailure)
        {
            return posted.Error;
        }

        await ledger.AddAsync(posted.Value, cancellationToken);
        await wallets.UpdateAsync(wallet, cancellationToken);

        return TransactionReceipt.For(posted.Value);
    }
}
