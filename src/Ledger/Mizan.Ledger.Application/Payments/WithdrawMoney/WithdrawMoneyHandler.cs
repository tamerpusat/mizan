using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Wallets;
using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Ledger.Application.Payments.WithdrawMoney;

/// <summary>
/// The money leaves the wallet at once, so that nobody can spend it a second time. What the bank makes of it comes later,
/// as a message.
/// </summary>
internal sealed class WithdrawMoneyHandler(
    IWalletRepository wallets, ILedgerRepository ledger, ICurrentUser currentUser, TimeProvider clock)
    : ICommandHandler<WithdrawMoneyCommand, TransactionReceipt>
{
    public async Task<Result<TransactionReceipt>> Handle(
        WithdrawMoneyCommand command, CancellationToken cancellationToken)
    {
        var iban = Iban.Parse(command.Iban);
        if (iban.IsFailure)
        {
            return iban.Error;
        }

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

        var now = clock.GetUtcNow();
        var alreadySent = await ledger.GetSentSinceAsync(
            wallet.Id, wallet.Currency, now - DailyLimit.Window, cancellationToken);

        var accounts = await ledger.GetHouseAccountsAsync(wallet.Currency, cancellationToken);
        var posted = LedgerTransaction.Withdraw(
            wallet, accounts.InTransit, iban.Value, amount.Value, alreadySent, currentUser.Id, now);
        if (posted.IsFailure)
        {
            return posted.Error;
        }

        await ledger.AddAsync(posted.Value, cancellationToken);
        await wallets.UpdateAsync(wallet, cancellationToken);

        return TransactionReceipt.For(posted.Value);
    }
}
