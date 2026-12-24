using System.Diagnostics;
using MediatR;
using Mizan.Application.Diagnostics;
using Mizan.SharedKernel;

namespace Mizan.Application.Behaviors;

/// <summary>
/// Makes every use case visible from the outside: as a span in the trace of its request, and as a
/// measurement of how long it took and how it ended. A refusal is a proper answer, so only an exception
/// counts as a failure.
/// </summary>
internal sealed class TelemetryBehavior<TRequest, TResponse>(UseCaseMetrics metrics, TimeProvider clock)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    private static readonly string UseCase = typeof(TRequest).Name;

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        using var span = Telemetry.Spans.StartActivity(UseCase);
        var startedAt = clock.GetTimestamp();

        try
        {
            var response = await next(cancellationToken);
            if (response.IsSuccess)
            {
                Report("succeeded", error: null);
            }
            else
            {
                Report("refused", response.Error.Code);
            }

            return response;
        }
        catch (Exception exception)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                Report("cancelled", exception.GetType().FullName);
            }
            else
            {
                Report("failed", exception.GetType().FullName);
                span?.SetStatus(ActivityStatusCode.Error);
                span?.AddException(exception);
            }

            throw;
        }

        void Report(string outcome, string? error)
        {
            metrics.Record(UseCase, outcome, error, clock.GetElapsedTime(startedAt));
            span?.SetTag("mizan.outcome", outcome);
            span?.SetTag("error.type", error);
        }
    }
}
