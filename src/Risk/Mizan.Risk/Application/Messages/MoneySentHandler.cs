using Mizan.Risk.Domain.Cases;
using Mizan.Risk.Domain.Rules;
using Mizan.Risk.Domain.Wallets;
using Mizan.UseCases.Messaging;

namespace Mizan.Risk.Application.Messages;

/// <summary>
/// Looks at every wallet again that is involved, whichever of them has sent the money. Messages can overtake each other:
/// the one that completes a pattern need not be the one that happened last.
/// </summary>
internal sealed class MoneySentHandler(
    IWalletRepository wallets, ICaseRepository cases, RuleBook rules, Thresholds thresholds, TimeProvider clock)
    : IMessageHandler<MoneyTransferred>, IMessageHandler<WithdrawalRequested>
{
    public Task HandleAsync(MoneyTransferred message, MessageContext context, CancellationToken cancellationToken) =>
        LookAtAsync(
            new Payment(
                message.TransactionId,
                message.Amount,
                message.Currency,
                Known(message.From),
                Known(message.To),
                context.OccurredAt),
            cancellationToken);

    public Task HandleAsync(WithdrawalRequested message, MessageContext context, CancellationToken cancellationToken) =>
        LookAtAsync(
            new Payment(
                message.TransactionId,
                message.Amount,
                message.Currency,
                Known(message.From),
                To: null,
                context.OccurredAt),
            cancellationToken);

    private async Task LookAtAsync(Payment payment, CancellationToken cancellationToken)
    {
        var activities = await wallets.RecordAsync(
            payment,
            thresholds.LargeAmountIn(payment.Currency),
            thresholds.AlmostLargeAmountIn(payment.Currency),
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
