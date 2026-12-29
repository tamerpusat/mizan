using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace Mizan.Gateway.Tests;

public sealed class GatewayTests(EchoService service) : IAsyncDisposable
{
    /// <summary>Nobody listens there.</summary>
    private const string Nowhere = "http://127.0.0.1:1";

    private readonly TestGateway _gateway = new(service.Address);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _gateway.DisposeAsync();

    [Fact]
    public async Task What_a_customer_sends_and_what_the_service_answers_arrive_unchanged()
    {
        using var payment = new HttpRequestMessage(HttpMethod.Post, "/api/v1/transfers?a=b");
        payment.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "a token");
        payment.Headers.Add("Idempotency-Key", "a key");
        payment.Content = new StringContent("""{"amount": 10}""", Encoding.UTF8, "application/json");

        var response = await _gateway.CreateClient().SendAsync(payment, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await response.Content.ReadFromJsonAsync<EchoService.Received>(Cancellation)).ShouldBe(new EchoService.Received(
            "POST", "/api/v1/transfers?a=b", "Bearer a token", "a key", """{"amount": 10}"""));
    }

    /// <summary>Everybody else would only say that they have never heard of it.</summary>
    [Theory]
    [InlineData("/api/v1/auth/login", "ledger")]
    [InlineData("/api/v1/wallets", "ledger")]
    [InlineData("/api/v1/notifications", "notifications")]
    [InlineData("/api/v1/risk/cases", "risk")]
    [InlineData("/api/v1/top-ups", "banking")]
    [InlineData("/api/v1/bank/statement", "banking")]
    [InlineData("/webhooks/bank", "banking")]
    public async Task Every_request_gets_to_the_service_that_is_in_charge(string path, string name)
    {
        await using var gateway = new TestGateway(addressOf: other => $"{service.Address}/{other}");

        var response = await gateway.CreateClient().PostAsync(path, content: null, Cancellation);

        (await response.Content.ReadFromJsonAsync<EchoService.Received>(Cancellation)).ShouldNotBeNull().Url
            .ShouldBe($"/{name}{path}");
    }

    /// <summary>The bank has signed every single byte of it, so nothing on the way may be changed.</summary>
    [Fact]
    public async Task What_the_bank_reports_arrives_unchanged()
    {
        const string Report = """{ "id" :"1",  "type":"transfer.executed" }""";
        using var body = new StringContent(Report, Encoding.UTF8, "application/json");

        var response = await _gateway.CreateClient().PostAsync("/webhooks/bank", body, Cancellation);

        (await response.Content.ReadFromJsonAsync<EchoService.Received>(Cancellation)).ShouldBe(
            new EchoService.Received("POST", "/webhooks/bank", Authorization: null, IdempotencyKey: null, Report));
    }

    /// <summary>The services trust each other with more than they tell the rest of the world.</summary>
    [Theory]
    [InlineData("/.well-known/jwks.json")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/openapi/ledger.json")]
    [InlineData("/docs")]
    [InlineData("/test-bank/pay")]
    public async Task What_is_not_meant_for_customers_cannot_be_reached(string url)
    {
        var response = await _gateway.CreateClient().GetAsync(url, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/api/v1/wallets")]
    public async Task No_answer_can_bring_scripts_from_elsewhere_into_the_page(string url)
    {
        var response = await _gateway.CreateClient().GetAsync(url, Cancellation);

        response.Headers.GetValues("Content-Security-Policy").ShouldHaveSingleItem().ShouldStartWith("default-src 'none';");
        response.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
    }

    [Fact]
    public async Task A_service_that_is_down_is_reported_and_the_rest_goes_on()
    {
        await using var gateway = new TestGateway(Nowhere);
        var client = gateway.CreateClient();

        var refused = await client.GetAsync("/api/v1/wallets", Cancellation);
        await refused.ShouldBeRefusedAsync(HttpStatusCode.BadGateway, "Service.Unavailable");

        (await client.GetAsync("/", Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.GetAsync("/health/ready", Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Whoever_waits_for_the_whole_system_learns_when_it_is_ready()
    {
        await using var alone = new TestGateway(Nowhere);

        var ready = await _gateway.CreateClient().GetAsync("/health/services", Cancellation);
        var notReady = await alone.CreateClient().GetAsync("/health/services", Cancellation);

        ready.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await StatesAsync(ready)).ShouldAllBe(state => state == "ready");
        notReady.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await StatesAsync(notReady)).ShouldAllBe(state => state == "not ready");
    }

    [Fact]
    public async Task Guessing_passwords_is_slowed_down_and_nobody_else_suffers()
    {
        var attacker = IPAddress.Parse("192.0.2.1");
        for (var i = 0; i < TestGateway.SignInsPerMinute; i++)
        {
            (await SendAsync("/api/v1/auth/login", attacker)).StatusCode.ShouldBe(StatusCodes.Status422UnprocessableEntity);
        }

        var refused = await SendAsync("/api/v1/auth/login", attacker);
        refused.StatusCode.ShouldBe(StatusCodes.Status429TooManyRequests);
        int.Parse(refused.Headers.RetryAfter.ToString(), null).ShouldBeInRange(1, 60);

        (await SendAsync("/api/v1/wallets", attacker)).StatusCode.ShouldBe(StatusCodes.Status422UnprocessableEntity);
        (await SendAsync("/api/v1/auth/login", IPAddress.Parse("192.0.2.2"))).StatusCode
            .ShouldBe(StatusCodes.Status422UnprocessableEntity);
    }

    private async Task<HttpResponse> SendAsync(string path, IPAddress from)
    {
        var context = await _gateway.Server.SendAsync(
            http =>
            {
                http.Request.Method = HttpMethods.Post;
                http.Request.Path = path;
                http.Connection.RemoteIpAddress = from;
            },
            Cancellation);
        return context.Response;
    }

    private static async Task<ICollection<string>> StatesAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Dictionary<string, string>>(Cancellation))!.Values;
}
