using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace Mizan.TestBank;

/// <param name="Id">Stays the same, however often the report is sent.</param>
/// <param name="Type">For example "transfer.executed".</param>
public sealed record Report(Guid Id, string Type, DateTimeOffset OccurredAt, object Data);

public sealed class PendingReports
{
    private readonly Channel<Report> _reports = Channel.CreateUnbounded<Report>();

    public void Add(Report report) => _reports.Writer.TryWrite(report);

    public IAsyncEnumerable<Report> ReadAllAsync(CancellationToken cancellationToken) =>
        _reports.Reader.ReadAllAsync(cancellationToken);
}

/// <summary>
/// Reports what has happened to the customer of the bank, and tries again until that one says that it has understood.
/// </summary>
public sealed partial class Reporter(
    PendingReports reports, HttpClient http, IOptions<BankOptions> options, TimeProvider clock, ILogger<Reporter> logger)
    : BackgroundService
{
    private const int MostAttempts = 10;

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Parallel.ForEachAsync(
            reports.ReadAllAsync(stoppingToken),
            new ParallelOptions { MaxDegreeOfParallelism = 8, CancellationToken = stoppingToken },
            async (report, cancellationToken) => await SendAsync(report, cancellationToken));

    private async Task SendAsync(Report report, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= MostAttempts; attempt++)
        {
            if (await TrySendAsync(report, cancellationToken))
            {
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(Math.Min(Math.Pow(2, attempt), 60)), clock, cancellationToken);
        }

        LogGivenUp(report.Type, report.Id);
    }

    private async Task<bool> TrySendAsync(Report report, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(report, JsonSerializerOptions.Web);
        using var request = new HttpRequestMessage(HttpMethod.Post, options.Value.ReportTo) { Content = new ByteArrayContent(body) };
        request.Content.Headers.ContentType = new("application/json");
        request.Headers.Add("Bank-Signature", Sign(options.Value.WebhookSecret, clock.GetUtcNow().ToUnixTimeSeconds(), body));

        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception exception) when (
            exception is HttpRequestException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return false;
        }
    }

    /// <summary>The time is signed as well, so that nobody can send an old report again.</summary>
    public static string Sign(string secret, long seconds, byte[] body)
    {
        byte[] signed = [.. Encoding.ASCII.GetBytes(string.Create(CultureInfo.InvariantCulture, $"{seconds}.")), .. body];
        var signature = Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signed));
        return string.Create(CultureInfo.InvariantCulture, $"t={seconds},v1={signature}");
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Nobody wants to hear {Type} {Id}")]
    private partial void LogGivenUp(string type, Guid id);
}
