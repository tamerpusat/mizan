namespace Mizan.Ledger.Api.Endpoints;

internal static class EndpointMapping
{
    /// <summary>Everything under /api/v1 needs a signed-in user, unless an endpoint says otherwise.</summary>
    public static void MapApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1").RequireAuthorization();

        api.MapAuthEndpoints();
        api.MapWalletEndpoints();
        api.MapTransferEndpoints();
        api.MapNotificationEndpoints();
        api.MapOperationsEndpoints();
    }
}
