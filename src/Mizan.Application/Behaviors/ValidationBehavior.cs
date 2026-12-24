using System.Text.Json;
using FluentValidation;
using MediatR;
using Mizan.SharedKernel;

namespace Mizan.Application.Behaviors;

/// <summary>Runs the validators of a request and stops malformed input before a transaction is opened.</summary>
internal sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result, IFailureFactory<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var failures = new List<FieldError>();

        foreach (var validator in validators)
        {
            var outcome = await validator.ValidateAsync(request, cancellationToken);
            failures.AddRange(outcome.Errors.Select(failure => new FieldError(
                JsonNamingPolicy.CamelCase.ConvertName(failure.PropertyName), failure.ErrorCode, failure.ErrorMessage)));
        }

        return failures.Count == 0
            ? await next(cancellationToken)
            : TResponse.Fail(new ValidationError(failures));
    }
}
