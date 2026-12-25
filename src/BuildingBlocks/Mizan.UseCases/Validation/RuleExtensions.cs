using FluentValidation;
using Mizan.SharedKernel;

namespace Mizan.UseCases.Validation;

public static class RuleExtensions
{
    private const decimal MaxAmount = 1_000_000m;

    /// <summary>Names the reason why a rule refuses a value, in the way that <see cref="Error"/> does.</summary>
    public static IRuleBuilderOptions<T, TProperty> WithError<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule, string code, string message) =>
        rule.WithErrorCode(code).WithMessage(message);

    public static IRuleBuilderOptions<T, TProperty> WithError<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule, Error error) =>
        rule.WithError(error.Code, error.Message);

    /// <summary>For every command that moves money.</summary>
    public static IRuleBuilderOptions<T, decimal> ValidAmount<T>(this IRuleBuilderInitial<T, decimal> rule) => rule
        .Cascade(CascadeMode.Stop)
        .GreaterThan(0).WithError(MoneyErrors.NotPositive)
        .LessThanOrEqualTo(MaxAmount).WithError("Amount.TooLarge", "The amount can be at most 1,000,000.00.")
        .PrecisionScale(19, Money.DecimalPlaces, ignoreTrailingZeros: true)
        .WithError(MoneyErrors.TooManyDecimals);

    public static IRuleBuilderOptions<T, int> ValidPageSize<T>(this IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(1, 100).WithError("Limit.OutOfRange", "The limit must be between 1 and 100.");
}
