using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Mizan.Api.Http;
using Mizan.Api.Security;
using Mizan.Application.Auth;
using Mizan.Application.Auth.Login;
using Mizan.Application.Auth.Register;

namespace Mizan.Api.Endpoints;

internal static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/auth")
            .WithTags("Authentication")
            .AllowAnonymous()
            .RequireRateLimiting(Policies.AuthRateLimit)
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
