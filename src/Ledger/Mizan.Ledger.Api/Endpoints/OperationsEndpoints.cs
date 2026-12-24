using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Mizan.Hosting.Http;
using Mizan.Hosting.Security;
using Mizan.Ledger.Application.Operations.GetRecentTransactions;
using Mizan.Ledger.Application.Operations.GetTrialBalance;
using Mizan.Ledger.Application.Operations.ReverseTransaction;
using Mizan.Ledger.Application.Operations.SetWalletStatus;
using Mizan.Ledger.Application.Payments;
using Mizan.Ledger.Domain.Wallets;

namespace Mizan.Ledger.Api.Endpoints;

internal static class OperationsEndpoints
{
    public static void MapOperationsEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/operations")
            .WithTags("Operations")
            .RequireAuthorization(Policies.Operator)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/trial-balance", GetTrialBalanceAsync)
            .WithSummary("Recalculate the ledger and prove that it balances");

        group.MapGet("/transactions", GetRecentTransactionsAsync)
            .WithSummary("List the latest transactions of all customers, or of one wallet")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/transactions/{transactionId:guid}/reversal", ReverseAsync)
            .WithSummary("Undo a transaction by posting its mirror image")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("/wallets/{walletNumber}/freeze", FreezeAsync)
            .WithSummary("Stop a wallet from sending and receiving")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/wallets/{walletNumber}/unfreeze", UnfreezeAsync)
            .WithSummary("Allow a frozen wallet to be used again")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<TrialBalance>, ProblemHttpResult>> GetTrialBalanceAsync(
        ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetTrialBalanceQuery(), cancellationToken)).ToOk();

    private static async Task<Results<Ok<IReadOnlyList<TransactionOverview>>, ProblemHttpResult>> GetRecentTransactionsAsync(
        ISender sender, CancellationToken cancellationToken, int limit = 20, string? walletNumber = null) =>
        (await sender.Send(new GetRecentTransactionsQuery(limit, walletNumber), cancellationToken)).ToOk();

    private static async Task<Results<Created<TransactionReceipt>, ProblemHttpResult>> ReverseAsync(
        Guid transactionId, ReversalRequest request, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new ReverseTransactionCommand(transactionId, request.Reason), cancellationToken)).ToCreated();

    private static async Task<Results<NoContent, ProblemHttpResult>> FreezeAsync(
        string walletNumber, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new SetWalletStatusCommand(walletNumber, WalletStatus.Frozen), cancellationToken)).ToNoContent();

    private static async Task<Results<NoContent, ProblemHttpResult>> UnfreezeAsync(
        string walletNumber, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new SetWalletStatusCommand(walletNumber, WalletStatus.Active), cancellationToken)).ToNoContent();

    internal sealed record ReversalRequest(string Reason);
}
