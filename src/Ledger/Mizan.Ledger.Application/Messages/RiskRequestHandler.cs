using Mizan.Ledger.Domain.Wallets;
using Mizan.UseCases.Messaging;

namespace Mizan.Ledger.Application.Messages;

/// <summary>Does what the risk service asks for.</summary>
internal sealed class RiskRequestHandler(IWalletRepository wallets, TimeProvider clock)
    : IMessageHandler<FreezeWalletMessage>, IMessageHandler<UnfreezeWalletMessage>
{
    public Task HandleAsync(
        FreezeWalletMessage message, MessageContext context, CancellationToken cancellationToken) =>
        FollowAsync(
            message.WalletId, new RiskRequest(message.CaseId, IsToFreeze: true, context.OccurredAt), cancellationToken);

    public Task HandleAsync(
        UnfreezeWalletMessage message, MessageContext context, CancellationToken cancellationToken) =>
        FollowAsync(
            message.WalletId, new RiskRequest(message.CaseId, IsToFreeze: false, context.OccurredAt), cancellationToken);

    private async Task FollowAsync(Guid walletId, RiskRequest request, CancellationToken cancellationToken)
    {
        var wallet = (await wallets.GetForUpdateAsync([walletId], cancellationToken)).Single();
        wallet.Follow(request, clock.GetUtcNow());
        await wallets.UpdateAsync(wallet, cancellationToken);
    }
}
