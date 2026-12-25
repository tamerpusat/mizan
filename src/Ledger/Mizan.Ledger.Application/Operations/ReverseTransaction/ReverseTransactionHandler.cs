using Mizan.Ledger.Application.Payments;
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
    IWalletRepository wallets, ILedgerRepository ledger, ICurrentUser currentUser, TimeProvider clock)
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

        var accounts = await ledger.GetHouseAccountsAsync(original.Amount.Currency, cancellationToken);
        var posted = LedgerTransaction.Reverse(
            original, [accounts.Settlement, .. affected], command.Reason, currentUser.Id, clock.GetUtcNow());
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
}
