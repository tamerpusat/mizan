using MediatR;
using Microsoft.Extensions.Logging;
using Mizan.SharedKernel;

namespace Mizan.UseCases.Behaviors;

/// <summary>
/// Logs what was requested, how it ended and how long it took. The request itself is never logged,
/// because it can hold passwords and amounts.
/// </summary>
internal sealed partial class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger, TimeProvider clock)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    // Most requests only look something up, and the measurements already tell how many there are and how long they take.
    private static readonly LogLevel LevelOfSuccess =
        typeof(TRequest).IsAssignableTo(typeof(ITransactionalRequest)) ? LogLevel.Information : LogLevel.Debug;

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var startedAt = clock.GetTimestamp();

        var response = await next(cancellationToken);

        var elapsed = clock.GetElapsedTime(startedAt).TotalMilliseconds;
        if (response.IsSuccess)
        {
            LogSucceeded(LevelOfSuccess, typeof(TRequest).Name, elapsed);
        }
        else
        {
            LogRefused(typeof(TRequest).Name, response.Error.Code, elapsed);
        }

        return response;
    }

    [LoggerMessage(Message = "{Request} succeeded in {ElapsedMs:0.0} ms")]
    private partial void LogSucceeded(LogLevel level, string request, double elapsedMs);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Request} refused with {ErrorCode} in {ElapsedMs:0.0} ms")]
    private partial void LogRefused(string request, string errorCode, double elapsedMs);
}
