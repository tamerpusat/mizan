using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Mizan.Api.Http;
using Mizan.Application.Payments;
using Mizan.Application.Payments.TransferMoney;

namespace Mizan.Api.Endpoints;

internal static class TransferEndpoints
{
    public static void MapTransferEndpoints(this IEndpointRouteBuilder api) =>
        api.MapPost("/transfers", TransferAsync)
            .WithTags("Transfers")
            .WithSummary("Send money to another customer's wallet")
            .WithDescription(
                "Repeating a request with the same Idempotency-Key returns the first response and sends nothing again.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

    private static async Task<Results<Created<TransactionReceipt>, ProblemHttpResult>> TransferAsync(
        TransferRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(
            new TransferMoneyCommand(
                request.SourceWalletId,
                request.DestinationWalletNumber,
                request.Amount,
                request.Description,
                idempotencyKey ?? string.Empty),
            cancellationToken))
        .ToCreated();

    internal sealed record TransferRequest(
        Guid SourceWalletId, string DestinationWalletNumber, decimal Amount, string? Description);
}
