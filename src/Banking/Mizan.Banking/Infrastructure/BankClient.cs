using System.Net;
using System.Text.Json;
using Mizan.Banking.Domain.Payouts;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace Mizan.Banking.Infrastructure;

/// <summary>Speaks the language of the bank, so that nobody else has to.</summary>
internal sealed partial class BankClient(HttpClient http, ILogger<BankClient> logger) : IBank
{
    public async Task<BankAnswer> OrderAsync(TransferOrder order, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.PostAsJsonAsync(
                "v1/transfers",
                new Request(order.Reference, order.Amount, order.Currency, order.Iban, order.RecipientName),
                cancellationToken);

            return response.StatusCode switch
            {
                HttpStatusCode.OK or HttpStatusCode.Created => Read(await ReadAsync(response, cancellationToken)),

                // The bank has understood the order, and will never carry it out.
                HttpStatusCode.UnprocessableEntity => Rejection(await ReadAsync(response, cancellationToken)),

                // Anything else is not about this order. A wrong key, for example, is no reason to send the money back.
                var status => throw new HttpRequestException($"The bank has answered with {(int)status}.", null, status),
            };
        }
        catch (Exception exception) when (
            exception is HttpRequestException or JsonException or TimeoutRejectedException or BrokenCircuitException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogNoAnswer(exception, order.Reference);
            throw new BankUnavailableException("The bank has not given a usable answer.", exception);
        }
    }

    private static BankAnswer Read(Response transfer) => transfer.Status switch
    {
        "pending" => new BankAnswer(PayoutStatus.Accepted),
        "executed" => new BankAnswer(PayoutStatus.Completed),
        "rejected" => Rejection(transfer),
        var status => throw new JsonException($"The bank says that the transfer is {status}, and nobody here knows what that means."),
    };

    private static BankAnswer Rejection(Response transfer) =>
        new(PayoutStatus.Rejected, ReasonCode.Meaning(transfer.Reason));

    private static async Task<Response> ReadAsync(HttpResponseMessage response, CancellationToken cancellationToken) =>
        await response.Content.ReadFromJsonAsync<Response>(cancellationToken) ?? throw new JsonException("The answer is empty.");

    [LoggerMessage(Level = LogLevel.Warning, Message = "The bank gave no answer about {Reference}. It will be asked again")]
    private partial void LogNoAnswer(Exception exception, Guid reference);

    private sealed record Request(Guid Reference, decimal Amount, string Currency, string Iban, string Name);

    private sealed record Response(string Status, string? Reason);
}
