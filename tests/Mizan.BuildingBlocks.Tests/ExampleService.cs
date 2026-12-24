using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using Mizan.Database;
using Mizan.Messaging;
using Mizan.Messaging.Inbox;
using Mizan.UseCases;
using Mizan.UseCases.Messaging;

[assembly: AssemblyFixture(typeof(PostgresServer))]
[assembly: AssemblyFixture(typeof(BrokerServer))]

namespace Mizan.BuildingBlocks.Tests;

/// <summary>
/// As little as a service can consist of: it sends notes, and writes down those that it receives. The clock only moves
/// when a test moves it.
/// </summary>
internal sealed class ExampleService : IAsyncDisposable
{
    private readonly ServiceProvider _services;
    private IHostedService[] _workers = [];

    private ExampleService(string name, string database, string broker, Func<string, Task>? whenHandling) =>
        _services = new ServiceCollection()
            .AddFakeLogging()
            .AddMetrics()
            .AddSingleton<TimeProvider>(Clock)
            .AddDatabase(name, database)
            .AddMessaging(name, broker)
            .AddOutbox()
            .AddInbox(typeof(ExampleService).Assembly)
            .AddSingleton(whenHandling ?? (_ => Task.CompletedTask))
            .BuildServiceProvider(validateScopes: true);

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 1, 15, 9, 30, 0, TimeSpan.Zero));

    public IMeterFactory Meters => _services.GetRequiredService<IMeterFactory>();

    /// <summary>What somebody who reads the log would have to care about.</summary>
    public IReadOnlyList<string> Complaints =>
    [
        .. _services.GetRequiredService<FakeLogCollector>().GetSnapshot()
            .Where(record => record.Level >= LogLevel.Warning)
            .Select(record => record.Message),
    ];

    /// <param name="database">Made by <see cref="ExampleDatabase"/>.</param>
    /// <param name="broker">Can be left out as long as nobody starts the workers.</param>
    /// <param name="name">One of the queues in ops/rabbitmq/definitions.json.</param>
    /// <param name="whenHandling">Is called for every note that arrives, after it has been written down.</param>
    public static async Task<ExampleService> CreateAsync(
        string database,
        string broker = "amqp://nowhere",
        string name = "notifications",
        Func<string, Task>? whenHandling = null)
    {
        var service = new ExampleService(name, database, broker, whenHandling);
        await service.QueryAsync<int>("CREATE TABLE notes (text text)");
        return service;
    }

    /// <summary>What otherwise happens when the application starts.</summary>
    public async Task StartWorkersAsync()
    {
        _workers = [.. _services.GetServices<IHostedService>()];
        foreach (var worker in _workers)
        {
            await worker.StartAsync(TestContext.Current.CancellationToken);
        }
    }

    public async Task<T> InScopeAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = _services.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    public Task<IReadOnlyList<T>> QueryAsync<T>(string sql) => InScopeAsync(services =>
        services.GetRequiredService<DbSession>().QueryAsync<T>(sql, null, TestContext.Current.CancellationToken));

    /// <summary>The notes that have been written down, in alphabetical order.</summary>
    public Task<IReadOnlyList<string>> NotesAsync() => QueryAsync<string>("SELECT text FROM notes ORDER BY text");

    public Task<bool> SendAsync(params string[] texts) => InScopeAsync(async services =>
    {
        await using var transaction = services.GetRequiredService<IUnitOfWork>().Begin();
        foreach (var text in texts)
        {
            services.GetRequiredService<IMessageSender>().Send(
                new Note(text), new MessageContext(Guid.CreateVersion7(), Clock.GetUtcNow()));
        }

        await transaction.CommitAsync(TestContext.Current.CancellationToken);
        return true;
    });

    /// <summary>Puts notes into the inbox, as if the broker had delivered them.</summary>
    public Task<bool> ReceiveAsync(params string[] texts) => InScopeAsync(async services =>
    {
        await services.GetRequiredService<InboxStore>().AddAsync(
            [.. texts.Select(text => new Message(
                Guid.CreateVersion7(), Note.Name, $$"""{"text":"{{text}}"}""", Clock.GetUtcNow(), TraceParent: null))],
            TestContext.Current.CancellationToken);
        return true;
    });

    /// <summary>Does what is to be done with the messages in the inbox, instead of the worker.</summary>
    public async Task HandleAllAsync()
    {
        while (await InScopeAsync(services =>
            services.GetRequiredService<InboxProcessor>().ProcessBatchAsync(TestContext.Current.CancellationToken)))
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var worker in _workers)
        {
            await worker.StopAsync(CancellationToken.None);
        }

        await _services.DisposeAsync();
    }
}

internal static class ExampleDatabase
{
    public static Task<string> CreateExampleDatabaseAsync(this PostgresServer server) =>
        server.CreateMigratedDatabaseAsync(typeof(Message).Assembly);
}
