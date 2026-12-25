using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Mizan.Workers;

/// <summary>
/// Looks every ten seconds how much is waiting somewhere, so that gauges can report it. Those who do the work cannot do
/// that themselves: one that has stopped would report nothing at all, and that is exactly when somebody should be told.
/// </summary>
/// <typeparam name="T">What there is to see at one moment.</typeparam>
public abstract partial class PeriodicReading<T>(IServiceScopeFactory scopes, TimeProvider clock, ILogger logger)
    : BackgroundService
    where T : class
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);

    /// <summary>Null while it is unknown. No figure is better than one that is out of date.</summary>
    private volatile T? _latest;

    protected abstract Task<T> ReadAsync(IServiceProvider services, CancellationToken cancellationToken);

    protected double AgeOf(DateTimeOffset? time) => (clock.GetUtcNow() - time)?.TotalSeconds ?? 0;

    protected IEnumerable<Measurement<TValue>> Report<TValue>(Func<T, TValue> figure)
        where TValue : struct =>
        _latest is { } latest ? [new Measurement<TValue>(figure(latest))] : [];

    protected sealed override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, clock);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                _latest = await ReadAsync(scope.ServiceProvider, stoppingToken);
            }
#pragma warning disable CA1031 // A database that is briefly unreachable must not end this for good.
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                _latest = null;
                LogFailed(exception, typeof(T).Name);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The {Reading} could not be read, so nobody knows it for the moment")]
    private partial void LogFailed(Exception exception, string reading);
}
