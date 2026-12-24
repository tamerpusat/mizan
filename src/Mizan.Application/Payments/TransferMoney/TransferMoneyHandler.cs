using Mizan.Application.Abstractions.Messaging;
using Mizan.Application.Abstractions.Security;
using Mizan.Domain.Ledger;
using Mizan.Domain.Wallets;
using Mizan.SharedKernel;

namespace Mizan.Application.Payments.TransferMoney;

internal sealed class TransferMoneyHandler(
    IWalletRepository wallets, ILedgerRepository ledger, ICurrentUser currentUser, TimeProvider clock)
    : ICommandHandler<TransferMoneyCommand, TransactionReceipt>
{
    private static readonly TimeSpan LimitWindow = TimeSpan.FromHours(24);

    public async Task<Result<TransactionReceipt>> Handle(
        TransferMoneyCommand command, CancellationToken cancellationToken)
    {
        var number = WalletNumber.Parse(command.DestinationWalletNumber);
        if (number.IsFailure)
        {
            return number.Error;
        }

        var destinationId = await wallets.FindIdAsync(number.Value, cancellationToken);
        if (destinationId is null)
        {
            return LedgerErrors.RecipientNotFound;
        }

        // From here on both wallets are locked, so neither the balance nor the amount sent today can
        // change between checking them and posting the transfer.
        var locked = await wallets.GetForUpdateAsync(
            [command.SourceWalletId, destinationId.Value], cancellationToken);

        var source = locked.SingleOrDefault(wallet => wallet.Id == command.SourceWalletId);
        if (source is null || source.OwnerId != currentUser.Id)
        {
            return WalletErrors.NotFound;
        }

        var destination = locked.Single(wallet => wallet.Id == destinationId);

        var amount = Money.CreatePositive(command.Amount, source.Currency);
        if (amount.IsFailure)
        {
            return amount.Error;
        }

        var now = clock.GetUtcNow();
        var alreadySent = await ledger.GetSentSinceAsync(
            source.Id, source.Currency, now - LimitWindow, cancellationToken);

        var posted = LedgerTransaction.Transfer(
            source, destination, amount.Value, alreadySent, command.Description, currentUser.Id, now);
        if (posted.IsFailure)
        {
            return posted.Error;
        }

        await ledger.AddAsync(posted.Value, cancellationToken);
        await wallets.UpdateAsync(source, cancellationToken);
        await wallets.UpdateAsync(destination, cancellationToken);

        return TransactionReceipt.For(posted.Value);
    }
}
