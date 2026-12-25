using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Mizan.Banking.Application.TopUps.GetTopUp;
using Mizan.Banking.Application.TopUps.StartTopUp;
using Mizan.Hosting.Http;

namespace Mizan.Banking.Api;

internal static class TopUpEndpoints
{
    public static void MapTopUps(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/top-ups")
            .WithTags("Top-ups")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", StartAsync)
            .WithSummary("Add money to one of my wallets")
            .WithDescription(
                "The answer says where to pay. The money is in the wallet as soon as the bank has reported that it has arrived.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapGet("/{id:guid}", GetAsync)
            .WithSummary("See whether a payment has arrived");
    }

    private static async Task<Results<Created<StartedTopUp>, ProblemHttpResult>> StartAsync(
        StartTopUpCommand command, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(command, cancellationToken)).ToCreated();

    private static async Task<Results<Ok<TopUpOverview>, ProblemHttpResult>> GetAsync(
        Guid id, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetTopUpQuery(id), cancellationToken)).ToOk();
}
