using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Mizan.SharedKernel;

namespace Mizan.Hosting.Http;

/// <summary>The only place where a business outcome becomes an HTTP status code.</summary>
public static class ResultExtensions
{
    public static Results<Ok<T>, ProblemHttpResult> ToOk<T>(this Result<T> result) =>
        result.IsSuccess ? TypedResults.Ok(result.Value) : ToProblem(result.Error);

    public static Results<Created<T>, ProblemHttpResult> ToCreated<T>(this Result<T> result) =>
        result.IsSuccess ? TypedResults.Created((string?)null, result.Value) : ToProblem(result.Error);

    public static Results<NoContent, ProblemHttpResult> ToNoContent(this Result result) =>
        result.IsSuccess ? TypedResults.NoContent() : ToProblem(result.Error);

    /// <summary>For what is only going to happen.</summary>
    public static Results<Accepted, ProblemHttpResult> ToAccepted(this Result result) =>
        result.IsSuccess ? TypedResults.Accepted((string?)null) : ToProblem(result.Error);

    /// <summary>RFC 9457 problem details, plus a "code" that clients can switch on.</summary>
    private static ProblemHttpResult ToProblem(Error error)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };

        if (error is ValidationError validation)
        {
            extensions["errors"] = validation.Fields
                .GroupBy(failure => failure.Field, failure => new { failure.Code, failure.Message })
                .ToDictionary(field => field.Key, field => field.ToArray());
        }

        return TypedResults.Problem(error.Message, statusCode: StatusCodeOf(error.Type), extensions: extensions);
    }

    private static int StatusCodeOf(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.BusinessRule => StatusCodes.Status422UnprocessableEntity,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "This error type has no status code."),
    };
}
