using Mizan.Ledger.Domain.Transactions;
using Mizan.Ledger.Domain.Wallets;
using Mizan.UseCases.Messaging;

namespace Mizan.Ledger.Application.Messages;

/// <summary>Books what the bank has made of a withdrawal.</summary>
internal sealed class BankOutcomeHandler(IWalletRepository wallets, ILedgerRepository ledger, TimeProvider clock)
    : IMessageHandler<CompleteWithdrawalMessage>, IMessageHandler<ReturnWithdrawalMessage>
{
    public Task HandleAsync(
        CompleteWithdrawalMessage message, MessageContext context, CancellationToken cancellationToken) =>
        FinishAsync(
            message.TransactionId,
            TransactionType.Payout,
            (withdrawal, wallet, accounts) => LedgerTransaction.PayOut(withdrawal, wallet, accounts, clock.GetUtcNow()),
            cancellationToken);

    public Task HandleAsync(
        ReturnWithdrawalMessage message, MessageContext context, CancellationToken cancellationToken) =>
        FinishAsync(
            message.TransactionId,
            TransactionType.Return,
            (withdrawal, wallet, accounts) =>
                LedgerTransaction.Return(withdrawal, wallet, accounts, message.Reason, clock.GetUtcNow()),
            cancellationToken);

    private async Task FinishAsync(
        Guid withdrawalId,
        TransactionType outcome,
        Func<LedgerTransaction, Wallet, HouseAccounts, LedgerTransaction> finish,
        CancellationToken cancellationToken)
    {
        var withdrawal = await ledger.GetAsync(withdrawalId, cancellationToken)
            ?? throw new InvalidOperationException($"The ledger knows of no withdrawal {withdrawalId}.");

        // Also if nothing changes in the wallet: whoever comes second waits here, and then sees what the first has done.
        var wallet = (await wallets.GetForUpdateAsync(
            [.. withdrawal.Entries.Select(entry => entry.AccountId)], cancellationToken)).Single();

        var known = await ledger.FindFollowUpAsync(withdrawalId, cancellationToken);
        if (known == outcome)
        {
            return;
        }

        if (known is not null)
        {
            throw new InvalidOperationException(
                $"The bank says {outcome} about the withdrawal {withdrawalId}, but the ledger has already booked its {known}.");
        }

        var accounts = await ledger.GetHouseAccountsAsync(withdrawal.Amount.Currency, cancellationToken);
        await ledger.AddAsync(finish(withdrawal, wallet, accounts), cancellationToken);
        await wallets.UpdateAsync(wallet, cancellationToken);
    }
}
