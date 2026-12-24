using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Mizan.Hosting.Http;
using Mizan.Notifications.Application.GetNotifications;

namespace Mizan.Notifications.Api;

internal static class NotificationEndpoints
{
    public static void MapNotifications(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/v1/notifications", GetAsync)
            .RequireAuthorization()
            .WithTags("Notifications")
            .WithSummary("Read my latest notifications")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static async Task<Results<Ok<IReadOnlyList<NotificationItem>>, ProblemHttpResult>> GetAsync(
        ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetNotificationsQuery(), cancellationToken)).ToOk();
}
