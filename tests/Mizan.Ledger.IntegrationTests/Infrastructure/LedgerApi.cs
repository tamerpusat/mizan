using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Mizan.Ledger.Application.Auth;
using Mizan.Ledger.Application.Wallets;

namespace Mizan.Ledger.IntegrationTests.Infrastructure;

/// <summary>
/// The complete service, configured as in production, with a database and a broker of its own. The tests of a class
/// share it; each one creates its own customers, so they do not get in each other's way.
/// </summary>
public class LedgerApi(PostgresServer server, BrokerServer brokerServer) : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string OperatorEmail = "operator@mizan.test";
    private const string Password = "a password for tests";

    private TestBroker _broker = null!;

    public string ConnectionString { get; private set; } = string.Empty;

    /// <summary>What the other services hear from this one.</summary>
    public Listener Listener { get; private set; } = null!;

    /// <summary>What the service hears that has to do with the bank.</summary>
    public Listener Banking { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        ConnectionString = await server.CreateEmptyDatabaseAsync();
        _broker = await brokerServer.CreateBrokerAsync();
        Listener = new Listener(_broker, "notifications");
        Banking = new Listener(_broker, "banking");
    }

    /// <summary>Registers a customer with a TRY wallet that holds the given balance.</summary>
    public async Task<Customer> NewCustomerAsync(decimal balance = 0, string name = "Test Customer")
    {
        var client = CreateClient();
        var registration = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { Email = $"{Guid.NewGuid():N}@mizan.test", FullName = name, Password });
        await SignInAsync(client, registration);

        var opened = await client.PostAsJsonAsync("/api/v1/wallets", new { Currency = "TRY" });
        opened.StatusCode.ShouldBe(HttpStatusCode.Created);
        var wallet = (await opened.Content.ReadFromJsonAsync<WalletSummary>())!;

        var customer = new Customer(client, wallet.Id, wallet.Number, name);
        if (balance > 0)
        {
            await DepositAsync(customer, balance);
        }

        return customer;
    }

    /// <returns>The id of the deposit.</returns>
    public Task<Guid> DepositAsync(Customer customer, decimal amount) => Services.DepositAsync(customer.WalletId, amount);

    public async Task<HttpClient> SignInAsOperatorAsync()
    {
        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { Email = OperatorEmail, Password });
        await SignInAsync(client, login);
        return client;
    }

    /// <summary>Puts a message into the queue of the service, addressed as another service would do it.</summary>
    public Task ReceiveAsync(string messageName, string body, DateTimeOffset occurredAt) =>
        _broker.DeliverAsync("ledger", messageName, body, occurredAt);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:Database", ConnectionString);
        builder.UseSetting("ConnectionStrings:Broker", _broker.ConnectionStringFor("ledger"));
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Tokens:SigningKey", TestKey.New());
        builder.UseSetting("Bank:ClockTolerance", "00:00:00");
        builder.UseSetting("Operator:Email", OperatorEmail);
        builder.UseSetting("Operator:Password", Password);
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
    }

    private static async Task SignInAsync(HttpClient client, HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        var user = (await response.Content.ReadFromJsonAsync<AuthenticatedUser>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user.AccessToken);
    }
}
