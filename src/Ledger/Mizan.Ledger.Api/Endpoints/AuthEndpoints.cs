using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Mizan.Hosting;
using Mizan.Hosting.Http;
using Mizan.Ledger.Application.Auth;
using Mizan.Ledger.Application.Auth.Login;
using Mizan.Ledger.Application.Auth.Register;

namespace Mizan.Ledger.Api.Endpoints;

internal static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/auth")
            .WithTags("Authentication")
            .AllowAnonymous()
            .KeepsProcessorBusy()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapPost("/register", RegisterAsync)
            .WithSummary("Create a customer account and sign in")
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/login", LoginAsync)
            .WithSummary("Exchange an email address and password for an access token")
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<Results<Created<AuthenticatedUser>, ProblemHttpResult>> RegisterAsync(
        RegisterCommand command, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(command, cancellationToken)).ToCreated();

    private static async Task<Results<Ok<AuthenticatedUser>, ProblemHttpResult>> LoginAsync(
        LoginQuery query, ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(query, cancellationToken)).ToOk();
}
