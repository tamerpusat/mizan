using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Mizan.Ledger.IntegrationTests.Infrastructure;

namespace Mizan.Ledger.IntegrationTests.Api;

public sealed class AccessTests(LedgerApi api, PostgresServer server) : IClassFixture<LedgerApi>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>Reads the routing table, so an endpoint that is added later is covered without touching this test.</summary>
    [Fact]
    public void Only_these_endpoints_work_without_signing_in()
    {
        var open = api.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAuthorizeData>() is null
                || endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(endpoint => endpoint.RoutePattern.RawText);

        open.ShouldBe(
            [
                "/api/v1/auth/register",
                "/api/v1/auth/login",
                "/health/live",
                "/health/ready",
                "/.well-known/openid-configuration",
                "/.well-known/jwks.json",
            ],
            ignoreOrder: true);
    }

    [Theory]
    [InlineData("GET", "/api/v1/operations/trial-balance")]
    [InlineData("GET", "/api/v1/operations/transactions")]
    [InlineData("POST", "/api/v1/operations/wallets/MZ00/freeze")]
    public async Task Customers_cannot_use_the_back_office(string method, string url)
    {
        var customer = await api.NewCustomerAsync();
        using var request = new HttpRequestMessage(new HttpMethod(method), url);

        var response = await customer.Client.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task A_token_that_was_tampered_with_is_refused()
    {
        var customer = await api.NewCustomerAsync();
        var token = customer.Client.DefaultRequestHeaders.Authorization!.Parameter!;
        var parts = token.Split('.');
        var signature = parts[2][0] == 'A' ? 'B' + parts[2][1..] : 'A' + parts[2][1..];
        customer.Client.DefaultRequestHeaders.Authorization = new("Bearer", $"{parts[0]}.{parts[1]}.{signature}");

        var response = await customer.Client.GetAsync("/api/v1/wallets", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    /// <summary>What the other services rely on. They are given the public key and nothing else.</summary>
    [Fact]
    public async Task Whoever_asks_for_the_key_can_check_a_token_but_not_issue_one()
    {
        var customer = await api.NewCustomerAsync();
        var client = api.CreateClient();

        var configuration = await client.GetFromJsonAsync<JsonElement>("/.well-known/openid-configuration", Cancellation);
        configuration.GetProperty("jwks_uri").GetString().ShouldBe("http://localhost/.well-known/jwks.json");
        var published = await client.GetStringAsync("/.well-known/jwks.json", Cancellation);
        var key = new JsonWebKeySet(published).Keys.ShouldHaveSingleItem();

        key.HasPrivateKey.ShouldBeFalse();
        published.ShouldNotContain("\"d\"");
        var token = await new JsonWebTokenHandler().ValidateTokenAsync(
            customer.Client.DefaultRequestHeaders.Authorization!.Parameter,
            new TokenValidationParameters
            {
                ValidIssuer = configuration.GetProperty("issuer").GetString(),
                ValidAudience = "mizan",
                IssuerSigningKey = key,
            });
        token.IsValid.ShouldBeTrue();
    }

    /// <summary>Otherwise the first customer who signs in would be the one to notice.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("a password instead of a key")]
    public async Task Without_a_usable_key_the_service_does_not_start(string key)
    {
        await using var broken = new ApiWithKey(server, key);
        await broken.InitializeAsync();

        Should.Throw<OptionsValidationException>(broken.CreateClient).Message.ShouldContain("SigningKey");
    }

    [Fact]
    public async Task Malformed_json_gets_a_problem_response_and_no_stack_trace()
    {
        var customer = await api.NewCustomerAsync();
        using var body = new StringContent("{ not json", System.Text.Encoding.UTF8, "application/json");

        var response = await customer.Client.PostAsync("/api/v1/transfers", body, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe("application/problem+json");
        (await response.Content.ReadAsStringAsync(Cancellation)).ShouldNotContain("Exception");
    }

    private sealed class ApiWithKey(PostgresServer server, string key) : LedgerApi(server)
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Tokens:SigningKey", key);
        }
    }
}
