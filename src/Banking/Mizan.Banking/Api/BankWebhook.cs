using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Mizan.Banking.Application.Messages;
using Mizan.Banking.Infrastructure;
using Mizan.UseCases.Messaging;

namespace Mizan.Banking.Api;

/// <summary>
/// The address to which the bank reports what has happened. It answers as soon as the report is stored, because the bank
/// does not wait for long, and sends everything again to which it gets no answer.
/// </summary>
internal static class BankWebhook
{
    public const string Path = "/webhooks/bank";

    private const int LongestReport = 64 * 1024;

    /// <summary>What the bank calls it, and under which name a handler waits for it.</summary>
    private static readonly Dictionary<string, string> Names = new()
    {
        ["transfer.executed"] = MessageNameAttribute.Of(typeof(TransferExecuted)),
        ["transfer.rejected"] = MessageNameAttribute.Of(typeof(TransferRejected)),
        ["payment.succeeded"] = MessageNameAttribute.Of(typeof(PaymentSucceeded)),
        ["payment.failed"] = MessageNameAttribute.Of(typeof(PaymentFailed)),
    };

    public static void MapBankWebhook(this IEndpointRouteBuilder app) =>
        app.MapPost(Path, ReceiveAsync)
            .WithMetadata(new RequestSizeLimitAttribute(LongestReport))
            .WithTags("Bank")
            .WithSummary("Tell what has become of a transfer or a payment")
            .WithDescription("For the bank only, which signs what it says in the header Bank-Signature.")
            .Accepts<Report>("application/json")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static async Task<Results<Accepted, UnauthorizedHttpResult, BadRequest>> ReceiveAsync(
        HttpRequest request, WebhookSignature signature, IInbox inbox, CancellationToken cancellationToken)
    {
        // The bytes as they are, because those were signed. Reading and writing the JSON would change some of them.
        using var body = new MemoryStream();
        await request.Body.CopyToAsync(body, cancellationToken);

        if (!signature.IsGenuine(request.Headers[WebhookSignature.Header], body.ToArray()))
        {
            return TypedResults.Unauthorized();
        }

        if (Read(body.ToArray()) is not { } report)
        {
            return TypedResults.BadRequest();
        }

        // The bank has more to say than anybody here needs to know.
        if (Names.TryGetValue(report.Type, out var name))
        {
            await inbox.ReceiveAsync(
                name, report.Data.GetRawText(), new MessageContext(report.Id, report.OccurredAt), cancellationToken);
        }

        return TypedResults.Accepted((string?)null);
    }

    private static Report? Read(byte[] body)
    {
        try
        {
            return JsonSerializer.Deserialize<Report>(body, ReportFormat);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static readonly JsonSerializerOptions ReportFormat = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    /// <param name="Id">Stays the same, however often the bank sends the report.</param>
    /// <param name="Type">For example "transfer.executed".</param>
    /// <param name="OccurredAt">When it happened.</param>
    /// <param name="Data">What exactly.</param>
    internal sealed record Report(Guid Id, string Type, DateTimeOffset OccurredAt, JsonElement Data);
}
