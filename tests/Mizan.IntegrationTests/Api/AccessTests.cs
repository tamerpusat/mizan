using System.Net.Http.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Mizan.IntegrationTests.Infrastructure;

namespace Mizan.IntegrationTests.Api;

public sealed class AccessTests(MizanApi api, PostgresServer server) : IClassFixture<MizanApi>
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
            ["/api/v1/auth/register", "/api/v1/auth/login", "/health/live", "/health/ready"], ignoreOrder: true);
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

    [Fact]
    public async Task Guessing_passwords_is_slowed_down()
    {
        await using var strictApi = new StrictApi(server);
        await strictApi.InitializeAsync();
        var client = strictApi.CreateClient();

        var responses = new List<HttpResponseMessage>();
        for (var i = 0; i < 5; i++)
        {
            responses.Add(await client.PostAsJsonAsync(
                "/api/v1/auth/login", new { Email = "someone@mizan.test", Password = $"guess {i}" }, Cancellation));
        }

        responses.Select(response => response.StatusCode).ShouldBe(
        [
            HttpStatusCode.Unauthorized,
            HttpStatusCode.Unauthorized,
            HttpStatusCode.Unauthorized,
            HttpStatusCode.TooManyRequests,
            HttpStatusCode.TooManyRequests,
        ]);
        responses[^1].Headers.RetryAfter.ShouldNotBeNull().Delta.ShouldNotBeNull().ShouldBeInRange(
            TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));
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

    private sealed class StrictApi(PostgresServer server) : MizanApi(server)
    {
        protected override int AuthRequestsPerMinute => 3;
    }
}
