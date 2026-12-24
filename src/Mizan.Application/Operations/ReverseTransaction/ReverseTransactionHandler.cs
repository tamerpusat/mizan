using Mizan.Application.Abstractions.Messaging;
using Mizan.Application.Abstractions.Security;
using Mizan.Application.Payments;
using Mizan.Domain.Ledger;
using Mizan.Domain.Wallets;
using Mizan.SharedKernel;

namespace Mizan.Application.Operations.ReverseTransaction;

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

        if (await ledger.IsReversedAsync(original.Id, cancellationToken))
        {
            return LedgerErrors.AlreadyReversed;
        }

        var settlement = await ledger.GetSettlementAccountAsync(original.Amount.Currency, cancellationToken);
        var posted = LedgerTransaction.Reverse(
            original, [settlement, .. affected], command.Reason, currentUser.Id, clock.GetUtcNow());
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
