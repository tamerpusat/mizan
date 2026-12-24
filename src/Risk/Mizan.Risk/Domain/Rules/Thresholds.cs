using System.ComponentModel.DataAnnotations;

namespace Mizan.Risk.Domain.Rules;

/// <summary>Where the rules draw their lines. Whoever watches them at work will want to move these now and then.</summary>
internal sealed class Thresholds
{
    /// <summary>From here on, an amount is worth a closer look. A test makes sure that every currency has one.</summary>
    [Required]
    [MinLength(1)]
    public Dictionary<string, decimal> LargeAmounts { get; init; } = [];

    /// <summary>What part of the money that has arrived has to be gone again within an hour.</summary>
    [Range(0.01, 1.0)]
    public decimal ShareThatIsPassedOn { get; init; } = 0.9m;

    [Range(2, int.MaxValue)]
    public int ManySenders { get; init; } = 10;

    /// <summary>What part of a large amount is suspiciously close to it.</summary>
    [Range(0.01, 1.0)]
    public decimal ShareThatIsAlmostLarge { get; init; } = 0.9m;

    [Range(2, int.MaxValue)]
    public int ManyAlmostLargePayments { get; init; } = 3;

    /// <summary>
    /// Without an amount, the payments in this currency are set aside. That is better than if nobody noticed that they
    /// are not looked at.
    /// </summary>
    public decimal LargeAmountIn(string currency) => LargeAmounts.TryGetValue(currency, out var amount)
        ? amount
        : throw new InvalidOperationException($"Nobody has said what is a lot of money in {currency}: Rules:LargeAmounts.");

    public decimal AlmostLargeAmountIn(string currency) => LargeAmountIn(currency) * ShareThatIsAlmostLarge;
}
