using Mizan.Risk.Domain.Wallets;

namespace Mizan.Risk.Domain.Rules;

/// <summary>Asks all rules.</summary>
internal sealed class RuleBook(IEnumerable<IRule> rules)
{
    /// <returns>The most serious thing that the rules have found, or null if there is nothing.</returns>
    public Finding? Check(WalletActivity activity) => rules
        .Select(rule => rule.Check(activity))
        .OfType<Finding>()
        .OrderByDescending(finding => finding.IsUrgent)
        .FirstOrDefault();
}
