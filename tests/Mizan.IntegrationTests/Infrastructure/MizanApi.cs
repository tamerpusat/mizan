using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Mizan.Application.Auth;
using Mizan.Application.Wallets;

namespace Mizan.IntegrationTests.Infrastructure;

/// <summary>
/// The complete application, configured as in production, on its own database. The tests of a class share
/// it; each one creates its own customers, so they do not get in each other's way.
/// </summary>
public class MizanApi(PostgresServer server) : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string OperatorEmail = "operator@mizan.test";
    private const string Password = "a password for tests";

    public string ConnectionString { get; private set; } = string.Empty;

    protected virtual int AuthRequestsPerMinute => 100_000;

    public async ValueTask InitializeAsync() => ConnectionString = await server.CreateEmptyDatabaseAsync();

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
            (await customer.DepositAsync(balance)).StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        return customer;
    }

    public async Task<HttpClient> SignInAsOperatorAsync()
    {
        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { Email = OperatorEmail, Password });
        await SignInAsync(client, login);
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:Mizan", ConnectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Jwt:SigningKey", "a signing key that only exists in the tests");
        builder.UseSetting("Operator:Email", OperatorEmail);
        builder.UseSetting("Operator:Password", Password);
        builder.UseSetting("RateLimiting:AuthRequestsPerMinute", $"{AuthRequestsPerMinute}");
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
    }

    private static async Task SignInAsync(HttpClient client, HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        var user = (await response.Content.ReadFromJsonAsync<AuthenticatedUser>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user.AccessToken);
    }
}
