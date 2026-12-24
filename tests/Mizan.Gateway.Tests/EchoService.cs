using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

[assembly: AssemblyFixture(typeof(Mizan.Gateway.Tests.EchoService))]

namespace Mizan.Gateway.Tests;

/// <summary>Stands in for the services behind the gateway. It refuses every request and says what it has received.</summary>
public sealed class EchoService : IAsyncLifetime
{
    private WebApplication? _app;

    public string Address => _app!.Urls.Single();

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        _app = builder.Build();
        _app.MapGet("/health/ready", () => "Healthy");
        _app.MapFallback(async (HttpRequest request) =>
        {
            using var body = new StreamReader(request.Body);
            var received = new Received(
                request.Method,
                $"{request.Path}{request.QueryString}",
                request.Headers.Authorization,
                request.Headers["Idempotency-Key"],
                await body.ReadToEndAsync());
            return Results.Json(received, statusCode: StatusCodes.Status422UnprocessableEntity);
        });
        await _app.StartAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }

    public sealed record Received(string Method, string Url, string? Authorization, string? IdempotencyKey, string Body);
}
