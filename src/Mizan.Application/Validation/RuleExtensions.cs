using FluentValidation;
using Mizan.SharedKernel;

namespace Mizan.Application.Validation;

internal static class RuleExtensions
{
    /// <summary>Names the reason why a rule refuses a value, in the way that <see cref="Error"/> does.</summary>
    public static IRuleBuilderOptions<T, TProperty> WithError<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule, string code, string message) =>
        rule.WithErrorCode(code).WithMessage(message);

    public static IRuleBuilderOptions<T, TProperty> WithError<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule, Error error) =>
        rule.WithError(error.Code, error.Message);

    public static IRuleBuilderOptions<T, int> ValidPageSize<T>(this IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(1, 100).WithError("Limit.OutOfRange", "The limit must be between 1 and 100.");
}
