using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Mizan.Messaging;

namespace Mizan.Testing;

/// <summary>
/// A complete service that knows the others only from their messages, configured as in production, with a database and a
/// broker of its own.
/// </summary>
/// <param name="name">The name of the service, which is also the name of its queue.</param>
/// <param name="postgres">Where it gets its database.</param>
/// <param name="rabbit">Where it gets its broker.</param>
/// <param name="issuer">Whose tokens it accepts.</param>
public abstract class ServiceUnderTest<TEntryPoint>(
    string name, PostgresServer postgres, BrokerServer rabbit, TestIssuer issuer)
    : WebApplicationFactory<TEntryPoint>, IAsyncLifetime
    where TEntryPoint : class
{
    private string _database = string.Empty;

    public TestBroker Broker { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        _database = await postgres.CreateEmptyDatabaseAsync();
        Broker = await rabbit.CreateBrokerAsync();

        // Asking for them starts the service. It should be there when the first message comes, and not find it later.
        _ = Services;
    }

    public HttpClient CreateClientFor(Guid userId, string role = "Customer") =>
        CreateClientWith(issuer.TokenFor(userId, role));

    public HttpClient CreateClientWith(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>Puts a message into the queue of the service, addressed as another service would do it.</summary>
    public Task ReceiveAsync(string messageName, string body) => ReceiveAsync(messageName, body, DateTimeOffset.UtcNow);

    public Task ReceiveAsync(string messageName, string body, DateTimeOffset occurredAt)
    {
        var message = new Message(Guid.CreateVersion7(), messageName, body, occurredAt, TraceParent: null);
        return Broker.PutAsync(name, Envelope.Address(message, "test"), body);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:Database", _database);
        builder.UseSetting("ConnectionStrings:Broker", Broker.ConnectionStringFor(name));
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Tokens:MetadataAddress", issuer.MetadataAddress);
        builder.UseSetting("Tokens:RequireHttpsMetadata", "false");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
    }
}

public static class ServiceExtensions
{
    /// <summary>
    /// What everybody can use who can reach the service. It comes from the routing table, so an endpoint that is added
    /// later is in it as well.
    /// </summary>
    public static IEnumerable<string?> GetEndpointsWithoutSignIn(this IServiceProvider services) =>
        services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAuthorizeData>() is null
                || endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(endpoint => endpoint.RoutePattern.RawText);
}
