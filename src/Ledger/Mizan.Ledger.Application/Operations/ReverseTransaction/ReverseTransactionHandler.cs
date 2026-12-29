using Mizan.Ledger.Application.Payments;
using Mizan.Ledger.Domain.Bank;
using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Wallets;
using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Ledger.Application.Operations.ReverseTransaction;

/// <summary>
/// Needs no idempotency key: a transaction can only be reversed once, so a repeated request is refused
/// by the business rule itself.
/// </summary>
internal sealed class ReverseTransactionHandler(
    IWalletRepository wallets, ILedgerRepository ledger, IBankBooks bank, ICurrentUser currentUser, TimeProvider clock)
    : ICommandHandler<ReverseTransactionCommand, TransactionReceipt>
{
    public async Task<Result<TransactionReceipt>> Handle(
        ReverseTransactionCommand command, CancellationToken cancellationToken)
    {
        var original = await ledger.GetAsync(command.TransactionId, cancellationToken);
        if (original is null)
        {
            return LedgerErrors.TransactionNotFound;
        }

        // Two reversals of the same transaction lock the same wallets, so the second one only gets to
        // the check below after the first has committed.
        var affected = await wallets.GetForUpdateAsync(
            [.. original.Entries.Select(entry => entry.AccountId)], cancellationToken);

        if (await ledger.FindFollowUpAsync(original.Id, cancellationToken) == TransactionType.Reversal)
        {
            return LedgerErrors.AlreadyReversed;
        }

        var posted = original.Type == TransactionType.Deposit
            ? await TakeBackAsync(original, affected.Single(), command.Reason, cancellationToken)
            : LedgerTransaction.Reverse(original, affected, command.Reason, currentUser.Id, clock.GetUtcNow());
        if (posted.IsFailure)
        {
            return posted.Error;
        }

        await ledger.AddAsync(posted.Value, cancellationToken);
        foreach (var wallet in affected)
        {
            await wallets.UpdateAsync(wallet, cancellationToken);
        }

        return TransactionReceipt.For(posted.Value);
    }

    private async Task<Result<LedgerTransaction>> TakeBackAsync(
        LedgerTransaction deposit, Wallet wallet, string reason, CancellationToken cancellationToken)
    {
        var difference = await bank.FindDifferenceAsync(deposit.Id, cancellationToken);
        var accounts = await ledger.GetHouseAccountsAsync(deposit.Amount.Currency, cancellationToken);
        return LedgerTransaction.TakeBack(
            deposit, difference, accounts.Settlement, wallet, reason, currentUser.Id, clock.GetUtcNow());
    }
}
