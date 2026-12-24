using Mizan.Risk.Domain.Wallets;

namespace Mizan.Risk.Domain.Rules;

internal sealed class PassThroughRule(Thresholds thresholds) : IRule
{
    public Finding? Check(WalletActivity activity) =>
        activity.ReceivedInAnHour >= thresholds.LargeAmountIn(activity.Currency)
        && activity.SentInAnHour >= activity.ReceivedInAnHour * thresholds.ShareThatIsPassedOn
            ? new Finding(
                Pattern.PassThrough,
                IsUrgent: true,
                activity.ReceivedInAnHour,
                activity.SentInAnHour,
                Count: null)
            : null;
}
