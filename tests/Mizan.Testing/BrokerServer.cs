using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace Mizan.Testing;

/// <summary>One real RabbitMQ for the whole run, in a container, with the configuration of the application.</summary>
public sealed class BrokerServer : IAsyncLifetime
{
    private const int Amqp = 5672;
    private const int Management = 15672;

    private static readonly byte[] Settings = Read("rabbitmq.conf");
    private static readonly byte[] Definitions = Read("definitions.json");

    private readonly HttpClient _management = new();
    private readonly IContainer _container = new ContainerBuilder("rabbitmq:4.4.2-management-alpine")
        .WithPortBinding(Amqp, assignRandomHostPort: true)
        .WithPortBinding(Management, assignRandomHostPort: true)
        .WithResourceMapping(Settings, FilePath.Of("/etc/rabbitmq/conf.d/20-mizan.conf"))
        .WithResourceMapping(Definitions, FilePath.Of("/etc/rabbitmq/definitions.json"))
        .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Server startup complete"))
        .Build();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        _management.BaseAddress = new Uri($"http://{_container.Hostname}:{_container.GetMappedPublicPort(Management)}/api/");
        _management.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{TestBroker.Operator}:{TestBroker.Operator}")));
    }

    /// <summary>
    /// A part of the broker that nobody else uses. It has the same queues, and the services may do the same in it, as
    /// in the application.
    /// </summary>
    public async Task<TestBroker> CreateBrokerAsync()
    {
        var virtualHost = $"test-{Guid.NewGuid():N}";
        await SucceedAsync(_management.PutAsync(new Uri($"vhosts/{virtualHost}", UriKind.Relative), content: null));

        using var definitions = new ByteArrayContent(Definitions);
        definitions.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        await SucceedAsync(_management.PostAsync(new Uri($"definitions/{virtualHost}", UriKind.Relative), definitions));

        var rights = JsonSerializer.Deserialize<UserRights>(Definitions, JsonSerializerOptions.Web)!;
        foreach (var permission in rights.Permissions)
        {
            await SucceedAsync(_management.PutAsJsonAsync($"permissions/{virtualHost}/{permission.User}", permission));
        }

        foreach (var permission in rights.TopicPermissions)
        {
            await SucceedAsync(_management.PutAsJsonAsync($"topic-permissions/{virtualHost}/{permission.User}", permission));
        }

        return new TestBroker(_container.Hostname, _container.GetMappedPublicPort(Amqp), virtualHost);
    }

    public ValueTask DisposeAsync()
    {
        _management.Dispose();
        return _container.DisposeAsync();
    }

    private static byte[] Read(string file) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "ops", "rabbitmq", file));

    private static async Task SucceedAsync(Task<HttpResponseMessage> request)
    {
        using var response = await request;
        response.EnsureSuccessStatusCode();
    }

    private sealed record UserRights(
        IReadOnlyList<Permission> Permissions,
        [property: JsonPropertyName("topic_permissions")] IReadOnlyList<TopicPermission> TopicPermissions);

    private sealed record Permission(
        [property: JsonPropertyName("user")] string User,
        [property: JsonPropertyName("configure")] string Configure,
        [property: JsonPropertyName("write")] string Write,
        [property: JsonPropertyName("read")] string Read);

    private sealed record TopicPermission(
        [property: JsonPropertyName("user")] string User,
        [property: JsonPropertyName("exchange")] string Exchange,
        [property: JsonPropertyName("write")] string Write,
        [property: JsonPropertyName("read")] string Read);
}
