using Mizan.Risk.Domain.Wallets;

namespace Mizan.Risk.Domain.Rules;

internal sealed class ManySendersRule(Thresholds thresholds) : IRule
{
    public Finding? Check(WalletActivity activity) =>
        activity.SendersInADay >= thresholds.ManySenders
        && activity.ReceivedInADay >= thresholds.LargeAmountIn(activity.Currency)
            ? new Finding(
                Pattern.ManySenders,
                IsUrgent: false,
                activity.ReceivedInADay,
                Sent: null,
                activity.SendersInADay)
            : null;
}
