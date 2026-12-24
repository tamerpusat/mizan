using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Mizan.Messaging;

/// <summary>
/// Works until the application stops. When something fails that will be there again later, such as the database or
/// the broker, it begins anew after a moment.
/// </summary>
internal abstract partial class PersistentWorker(ILogger logger) : BackgroundService
{
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(1);

    /// <summary>Most outages last longer than a second, and would fill the log with one and the same line.</summary>
    private static readonly TimeSpan BetweenReports = TimeSpan.FromMinutes(1);

    protected abstract Task WorkAsync(CancellationToken stoppingToken);

    protected sealed override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        long? reportedAt = null;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await WorkAsync(stoppingToken);
            }
#pragma warning disable CA1031 // Whatever it was, to stop for good would be worse.
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                if (reportedAt is null || Stopwatch.GetElapsedTime(reportedAt.Value) > BetweenReports)
                {
                    reportedAt = Stopwatch.GetTimestamp();
                    LogBeginsAnew(exception, GetType().Name);
                }

                await Task.Delay(Pause, stoppingToken);
            }
        }
    }

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "The {Worker} was interrupted. It begins anew every second, and reports again in a minute if that does not help")]
    private partial void LogBeginsAnew(Exception exception, string worker);
}
