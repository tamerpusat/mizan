using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Mizan.Hosting.Http;
using Mizan.Ledger.Application.Payments;
using Mizan.Ledger.Application.Payments.DepositMoney;
using Mizan.Ledger.Application.Payments.WithdrawMoney;
using Mizan.Ledger.Application.Wallets;
using Mizan.Ledger.Application.Wallets.GetMyWallets;
using Mizan.Ledger.Application.Wallets.GetStatement;
using Mizan.Ledger.Application.Wallets.OpenWallet;

namespace Mizan.Ledger.Api.Endpoints;

internal static class WalletEndpoints
{
    public static void MapWalletEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/wallets")
            .WithTags("Wallets")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", GetMineAsync)
            .WithSummary("List my wallets");

        group.MapPost("/", OpenAsync)
            .WithSummary("Open a wallet in a currency I do not have yet")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{walletId:guid}/statement", GetStatementAsync)
            .WithSummary("Read a wallet's ledger entries, newest first")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{walletId:guid}/deposits", DepositAsync)
            .WithSummary("Add money from outside")
            .WithDescription("Stands in for the callback that a bank or card processor would send after a payment.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("/{walletId:guid}/withdrawals", WithdrawAsync)
            .WithSummary("Send money to my own account at a bank")
            .WithDescription(
                "The money leaves the wallet at once. The statement and the notifications say later whether the bank has paid it out.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static async Task<Results<Ok<IReadOnlyList<WalletSummary>>, ProblemHttpResult>> GetMineAsync(
        ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetMyWalletsQuery(), cancellationToken)).ToOk();

    private static async Task<Results<Created<WalletSummary>, ProblemHttpResult>> OpenAsync(
        OpenWalletCommand command, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(command, cancellationToken)).ToCreated();

    private static async Task<Results<Ok<Statement>, ProblemHttpResult>> GetStatementAsync(
        Guid walletId, ISender sender, CancellationToken cancellationToken, long? before = null, int limit = 20) =>
        (await sender.Send(new GetStatementQuery(walletId, before, limit), cancellationToken)).ToOk();

    private static async Task<Results<Created<TransactionReceipt>, ProblemHttpResult>> DepositAsync(
        Guid walletId,
        DepositRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(
            new DepositMoneyCommand(walletId, request.Amount, idempotencyKey ?? string.Empty), cancellationToken))
        .ToCreated();

    private static async Task<Results<Created<TransactionReceipt>, ProblemHttpResult>> WithdrawAsync(
        Guid walletId,
        WithdrawalRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(
            new WithdrawMoneyCommand(walletId, request.Amount, request.Iban, idempotencyKey ?? string.Empty),
            cancellationToken))
        .ToCreated();

    internal sealed record DepositRequest(decimal Amount);

    internal sealed record WithdrawalRequest(decimal Amount, string Iban);
}
