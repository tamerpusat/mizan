using Mizan.Risk.Domain.Wallets;

namespace Mizan.Risk.Domain.Rules;

internal sealed class SplittingRule(Thresholds thresholds) : IRule
{
    public Finding? Check(WalletActivity activity) =>
        activity.AlmostLargePaymentsInADay >= thresholds.ManyAlmostLargePayments
            ? new Finding(
                Pattern.Splitting,
                IsUrgent: false,
                Received: null,
                activity.SentAlmostLargeInADay,
                activity.AlmostLargePaymentsInADay)
            : null;
}
