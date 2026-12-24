using Mizan.Risk.Domain.Cases;
using Mizan.Risk.Domain.Rules;
using Mizan.Risk.Domain.Wallets;
using Mizan.UseCases.Messaging;

namespace Mizan.Risk.Application.Messages;

/// <summary>
/// Looks at both wallets again, whichever of them the message is about. Messages can overtake each other: the one that
/// completes a pattern need not be the one that happened last.
/// </summary>
internal sealed class MoneyTransferredHandler(
    IWalletRepository wallets, ICaseRepository cases, RuleBook rules, Thresholds thresholds, TimeProvider clock)
    : IMessageHandler<MoneyTransferred>
{
    public async Task HandleAsync(MoneyTransferred message, MessageContext context, CancellationToken cancellationToken)
    {
        var activities = await wallets.RecordAsync(
            new Transfer(
                message.TransactionId,
                message.Amount,
                message.Currency,
                Known(message.From),
                Known(message.To),
                context.OccurredAt),
            thresholds.LargeAmountIn(message.Currency),
            thresholds.AlmostLargeAmountIn(message.Currency),
            cancellationToken);

        foreach (var activity in activities)
        {
            if (rules.Check(activity) is { } finding)
            {
                await ReportAsync(activity.WalletId, finding, cancellationToken);
            }
        }
    }

    private async Task ReportAsync(Guid walletId, Finding finding, CancellationToken cancellationToken)
    {
        var open = await cases.FindOpenAsync(walletId, cancellationToken);
        if (open is null)
        {
            await cases.AddAsync(RiskCase.Open(walletId, finding, clock.GetUtcNow()), cancellationToken);
        }
        else if (open.Add(finding, clock.GetUtcNow()))
        {
            await cases.UpdateAsync(open, cancellationToken);
        }
    }

    private static KnownWallet Known(WalletInMessage wallet) => new(wallet.WalletId, wallet.WalletNumber, wallet.OwnerName);
}
