using FluentValidation;
using Mizan.Ledger.Domain.Transactions;
using Mizan.UseCases.Validation;

namespace Mizan.Ledger.Application.Payments;

/// <summary>Rules that every command that moves money shares.</summary>
internal static class ValidationRules
{
    private const decimal MaxAmount = 1_000_000m;

    public static IRuleBuilderOptions<T, decimal> ValidAmount<T>(this IRuleBuilderInitial<T, decimal> rule) => rule
        .Cascade(CascadeMode.Stop)
        .GreaterThan(0).WithError(MoneyErrors.NotPositive)
        .LessThanOrEqualTo(MaxAmount).WithError("Amount.TooLarge", "The amount can be at most 1,000,000.00.")
        .PrecisionScale(19, Money.DecimalPlaces, ignoreTrailingZeros: true)
        .WithError(MoneyErrors.TooManyDecimals);

    public static IRuleBuilderOptions<T, string> ValidIdempotencyKey<T>(this IRuleBuilderInitial<T, string> rule) => rule
        .Cascade(CascadeMode.Stop)
        .NotEmpty()
        .WithError("IdempotencyKey.Required", "Send an Idempotency-Key header, for example a new UUID for every payment.")
        .MaximumLength(100)
        .WithError("IdempotencyKey.TooLong", "The idempotency key can have at most 100 characters.");
}
