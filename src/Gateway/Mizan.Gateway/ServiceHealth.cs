using Yarp.ReverseProxy;
using Yarp.ReverseProxy.Model;

namespace Mizan.Gateway;

/// <summary>
/// Says whether everything behind the gateway is ready, for whoever has just started the whole system and
/// waits to use it. This does not decide whether the gateway itself gets requests: then one service that is
/// down would take all others with it.
/// </summary>
internal static class ServiceHealth
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(2);

    public static void MapServiceHealth(this IEndpointRouteBuilder app) =>
        app.MapGet("/health/services", async (IProxyStateLookup proxy, CancellationToken cancellationToken) =>
        {
            var services = proxy.GetClusters().OrderBy(service => service.ClusterId).ToList();
            var answers = await Task.WhenAll(services.Select(service => IsReadyAsync(service, cancellationToken)));

            return Results.Json(
                services.Zip(answers).ToDictionary(pair => pair.First.ClusterId, pair => pair.Second ? "ready" : "not ready"),
                statusCode: answers.All(isReady => isReady) ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
        });

    /// <summary>Asks on the same way that all requests take.</summary>
    private static async Task<bool> IsReadyAsync(ClusterState service, CancellationToken cancellationToken)
    {
        using var patience = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        patience.CancelAfter(Patience);

        foreach (var instance in service.DestinationsState.AllDestinations)
        {
            var address = new Uri(new Uri(instance.Model.Config.Address), "/health/ready");
            using var question = new HttpRequestMessage(HttpMethod.Get, address);
            try
            {
                using var answer = await service.Model.HttpClient.SendAsync(question, patience.Token);
                if (answer.IsSuccessStatusCode)
                {
                    return true;
                }
            }
            catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
            {
                // It does not answer. Perhaps another instance does.
            }
        }

        return false;
    }
}
