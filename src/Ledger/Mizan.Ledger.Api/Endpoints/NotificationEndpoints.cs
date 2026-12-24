using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Mizan.Hosting.Http;
using Mizan.Ledger.Application.Notifications.GetNotifications;

namespace Mizan.Ledger.Api.Endpoints;

internal static class NotificationEndpoints
{
    public static void MapNotificationEndpoints(this IEndpointRouteBuilder api) =>
        api.MapGet("/notifications", GetAsync)
            .WithTags("Notifications")
            .WithSummary("Read my latest notifications")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

    private static async Task<Results<Ok<IReadOnlyList<NotificationItem>>, ProblemHttpResult>> GetAsync(
        ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetNotificationsQuery(), cancellationToken)).ToOk();
}
