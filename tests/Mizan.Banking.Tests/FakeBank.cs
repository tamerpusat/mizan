using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Mizan.Banking.Tests;

/// <summary>
/// A bank that does what a test tells it to, and remembers what it was asked. If it was told nothing, it says "pending" to
/// every order, and knows of no payment.
/// </summary>
public sealed class FakeBank : IAsyncLifetime
{
    public const string ApiKey = "key of the tests";

    private readonly ConcurrentQueue<Received> _received = new();
    private readonly ConcurrentQueue<Guid> _askedAbout = new();
    private readonly ConcurrentDictionary<string, Queue<Answer>> _answers = new();
    private WebApplication? _app;

    /// <summary>What happens to the connection or what is written on it.</summary>
    public delegate Task Answer(HttpContext http);

    public string Address => _app!.Urls.Single();

    /// <summary>The bank has lost its answer, or its computer has.</summary>
    public static Answer HangUp => http =>
    {
        http.Abort();
        return Task.CompletedTask;
    };

    /// <summary>The bank begins to answer, and never comes to an end.</summary>
    public static Answer FallSilent => async http =>
    {
        http.Response.ContentType = "application/json";
        await http.Response.WriteAsync("""{"status":""");
        await http.Response.Body.FlushAsync();
        await Task.Delay(Timeout.Infinite, http.RequestAborted);
    };

    public static Answer Say(string status, string? reason = null, HttpStatusCode code = HttpStatusCode.OK) =>
        http => Results.Json(new { status, reason }, statusCode: (int)code).ExecuteAsync(http);

    public static Answer Write(HttpStatusCode code, string body) =>
        http => Results.Content(body, "application/json", statusCode: (int)code).ExecuteAsync(http);

    public static Answer After(TimeSpan time, Answer answer) => async http =>
    {
        await Task.Delay(time, http.RequestAborted);
        await answer(http);
    };

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        _app = builder.Build();
        _app.MapPost("/v1/transfers", async (HttpContext http) =>
        {
            var order = (await http.Request.ReadFromJsonAsync<JsonElement>())!;
            var iban = order.GetProperty("iban").GetString()!;
            _received.Enqueue(new Received(
                order, http.Request.Headers.Authorization.ToString(), http.Request.Headers.TraceParent.ToString()));

            await NextAnswer(iban, otherwise: Say("pending", code: HttpStatusCode.Created))(http);
        });
        _app.MapGet("/v1/payments/{reference:guid}", async (Guid reference, HttpContext http) =>
        {
            _askedAbout.Enqueue(reference);
            await NextAnswer(reference.ToString(), otherwise: Write(HttpStatusCode.NotFound, "{}"))(http);
        });
        await _app.StartAsync();
    }

    /// <summary>
    /// What it says to the orders for an account, or to questions about a payment, one after the other. It stays with the
    /// last one.
    /// </summary>
    /// <param name="about">The number of the account, or the reference of the payment.</param>
    /// <param name="answers">Its answers.</param>
    public void WillAnswer(string about, params Answer[] answers) => _answers[about] = new Queue<Answer>(answers);

    public int CountQuestionsAbout(Guid payment) => _askedAbout.Count(reference => reference == payment);

    public IReadOnlyList<Received> OrdersFor(string iban) => [.. _received.Where(received => received.Iban == iban)];

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }

    private Answer NextAnswer(string about, Answer otherwise)
    {
        if (!_answers.TryGetValue(about, out var answers))
        {
            return otherwise;
        }

        lock (answers)
        {
            return answers.Count > 1 ? answers.Dequeue() : answers.Peek();
        }
    }

    public sealed record Received(JsonElement Order, string Authorization, string TraceParent)
    {
        public Guid Reference => Order.GetProperty("reference").GetGuid();

        public string Iban => Order.GetProperty("iban").GetString()!;
    }
}
