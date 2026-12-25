using Mizan.Banking.Domain.Wallets;
using Mizan.SharedKernel;
using Mizan.UseCases.Messaging;

namespace Mizan.Banking.Application.Messages;

/// <summary>
/// Keeps in mind which wallets there are and whom they belong to. So the ledger need not be asked every time that somebody
/// wants to pay, and need not even be there.
/// </summary>
internal sealed class WalletNewsHandler(IWalletDirectory wallets)
    : IMessageHandler<WalletOpened>, IMessageHandler<WalletFrozen>, IMessageHandler<WalletUnfrozen>
{
    public Task HandleAsync(WalletOpened message, MessageContext context, CancellationToken cancellationToken) =>
        LearnAsync(message.Wallet, message.Currency, isFrozen: false, context, cancellationToken);

    public Task HandleAsync(WalletFrozen message, MessageContext context, CancellationToken cancellationToken) =>
        LearnAsync(message.Wallet, message.Currency, isFrozen: true, context, cancellationToken);

    public Task HandleAsync(WalletUnfrozen message, MessageContext context, CancellationToken cancellationToken) =>
        LearnAsync(message.Wallet, message.Currency, isFrozen: false, context, cancellationToken);

    private Task LearnAsync(
        WalletInMessage wallet, string currency, bool isFrozen, MessageContext context, CancellationToken cancellationToken) =>
        wallets.LearnAsync(
            new KnownWallet(wallet.WalletId, wallet.OwnerId, Currency.FromCode(currency).Value, isFrozen),
            context.OccurredAt,
            cancellationToken);
}
