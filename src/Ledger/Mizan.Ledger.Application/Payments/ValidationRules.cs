using FluentValidation;
using Mizan.UseCases.Validation;

namespace Mizan.Ledger.Application.Payments;

/// <summary>Rules that every command that moves money shares.</summary>
internal static class ValidationRules
{
    public static IRuleBuilderOptions<T, string> ValidIdempotencyKey<T>(this IRuleBuilderInitial<T, string> rule) => rule
        .Cascade(CascadeMode.Stop)
        .NotEmpty()
        .WithError("IdempotencyKey.Required", "Send an Idempotency-Key header, for example a new UUID for every payment.")
        .MaximumLength(100)
        .WithError("IdempotencyKey.TooLong", "The idempotency key can have at most 100 characters.");
}
