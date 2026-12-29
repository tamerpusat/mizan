using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Xml;
using Mizan.Banking.Domain;
using Mizan.Banking.Domain.Payouts;
using Mizan.Banking.Domain.Statements;
using Mizan.Banking.Domain.TopUps;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace Mizan.Banking.Infrastructure;

/// <summary>Speaks the language of the bank, so that nobody else has to.</summary>
internal sealed partial class BankClient(HttpClient http, ILogger<BankClient> logger) : IBank
{
    public Task<BankAnswer> OrderAsync(TransferOrder order, CancellationToken cancellationToken) => AskAsync(
        $"{order.Reference}",
        () => http.PostAsJsonAsync(
            "v1/transfers",
            new Request(order.Reference, order.Amount, order.Currency, order.Iban, order.RecipientName),
            cancellationToken),
        async response => response.StatusCode switch
        {
            HttpStatusCode.OK or HttpStatusCode.Created => ReadTransfer(await ReadAsync(response, cancellationToken)),

            // The bank has understood the order, and will never carry it out.
            HttpStatusCode.UnprocessableEntity => Rejection(await ReadAsync(response, cancellationToken)),

            var status => throw Unexpected(status),
        },
        cancellationToken);

    public Task<PaymentState> FindPaymentAsync(Guid reference, CancellationToken cancellationToken) => AskAsync(
        $"{reference}",
        () => http.GetAsync(new Uri($"v1/payments/{reference}", UriKind.Relative), cancellationToken),
        async response => response.StatusCode switch
        {
            HttpStatusCode.OK => ReadPayment(await ReadAsync(response, cancellationToken)),

            // The bank only hears of a payment when the customer gets there.
            HttpStatusCode.NotFound => PaymentState.Open,

            var status => throw Unexpected(status),
        },
        cancellationToken);

    public Task<IReadOnlyList<AccountStatement>> GetStatementsAsync(DateOnly day, CancellationToken cancellationToken)
    {
        var date = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return AskAsync(
            date,
            () => http.GetAsync(new Uri($"v1/statements/{date}", UriKind.Relative), cancellationToken),
            async response => response.StatusCode == HttpStatusCode.OK
                ? await StatementReader.ReadAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken)
                : throw Unexpected(response.StatusCode),
            cancellationToken);
    }

    private async Task<T> AskAsync<T>(
        string about,
        Func<Task<HttpResponseMessage>> ask,
        Func<HttpResponseMessage, Task<T>> understand,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await ask();
            return await understand(response);
        }
        catch (Exception exception) when (
            exception is HttpRequestException or TimeoutRejectedException or BrokenCircuitException
                or JsonException or XmlException or FormatException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogNoAnswer(exception, about);
            throw new BankUnavailableException("The bank has not given a usable answer.", exception);
        }
    }

    private static BankAnswer ReadTransfer(Response transfer) => transfer.Status switch
    {
        "pending" => new BankAnswer(PayoutStatus.Accepted),
        "executed" => new BankAnswer(PayoutStatus.Completed),
        "rejected" => Rejection(transfer),
        var status => throw Unknown(status),
    };

    private static PaymentState ReadPayment(Response payment) => payment.Status switch
    {
        "open" => PaymentState.Open,
        "succeeded" => PaymentState.Paid,
        "failed" => PaymentState.Failed,
        var status => throw Unknown(status),
    };

    private static BankAnswer Rejection(Response transfer) =>
        new(PayoutStatus.Rejected, ReasonCode.Meaning(transfer.Reason));

    /// <summary>
    /// This is not about the single matter. A wrong key, for example, is no reason to send somebody's money back.
    /// </summary>
    private static HttpRequestException Unexpected(HttpStatusCode status) =>
        new($"The bank has answered with {(int)status}.", inner: null, status);

    private static JsonException Unknown(string status) =>
        new($"The bank says \"{status}\", and nobody here knows what that means.");

    private static async Task<Response> ReadAsync(HttpResponseMessage response, CancellationToken cancellationToken) =>
        await response.Content.ReadFromJsonAsync<Response>(cancellationToken) ?? throw new JsonException("The answer is empty.");

    [LoggerMessage(Level = LogLevel.Warning, Message = "The bank gave no answer about {Matter}. It will be asked again")]
    private partial void LogNoAnswer(Exception exception, string matter);

    private sealed record Request(Guid Reference, decimal Amount, string Currency, string Iban, string Name);

    private sealed record Response(string Status, string? Reason);
}
