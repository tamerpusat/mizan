using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Mizan.Hosting.Http;
using Mizan.Hosting.Security;
using Mizan.Risk.Application.DecideCase;
using Mizan.Risk.Application.GetOpenCases;

namespace Mizan.Risk.Api;

internal static class CaseEndpoints
{
    public static void MapCases(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/risk/cases")
            .WithTags("Risk")
            .RequireAuthorization(Policies.Operator)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", GetOpenAsync)
            .WithSummary("List the suspicious wallets that nobody has decided about");

        group.MapPost("/{caseId:guid}/confirm", ConfirmAsync)
            .WithSummary("Say that the suspicion is right: the wallet stays frozen")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{caseId:guid}/dismiss", DismissAsync)
            .WithSummary("Say that everything is fine: the wallet can be used")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<IReadOnlyList<CaseOverview>>, ProblemHttpResult>> GetOpenAsync(
        ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetOpenCasesQuery(), cancellationToken)).ToOk();

    private static async Task<Results<NoContent, ProblemHttpResult>> ConfirmAsync(
        Guid caseId, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new DecideCaseCommand(caseId, IsSuspicionRight: true), cancellationToken)).ToNoContent();

    private static async Task<Results<NoContent, ProblemHttpResult>> DismissAsync(
        Guid caseId, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new DecideCaseCommand(caseId, IsSuspicionRight: false), cancellationToken)).ToNoContent();
}
