using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Mizan.Banking.Application.Statements.RequestStatement;
using Mizan.Hosting.Http;
using Mizan.Hosting.Security;

namespace Mizan.Banking.Api;

internal static class StatementEndpoints
{
    public static void MapStatements(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/v1/bank/statement", RequestAsync)
            .WithTags("Bank")
            .RequireAuthorization(Policies.Operator)
            .WithSummary("Ask the bank now what it has booked today")
            .WithDescription("It is asked every night anyway. The ledger shows what the comparison with its own books says.")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

    private static async Task<Results<Accepted, ProblemHttpResult>> RequestAsync(
        ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new RequestStatementCommand(), cancellationToken)).ToAccepted();
}
