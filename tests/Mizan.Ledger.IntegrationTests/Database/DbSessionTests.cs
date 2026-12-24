using Microsoft.Extensions.DependencyInjection;
using Mizan.Database;
using Mizan.Ledger.IntegrationTests.Infrastructure;
using Mizan.Ledger.Persistence;

namespace Mizan.Ledger.IntegrationTests.Database;

public sealed class DbSessionTests(PostgresServer server)
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task What_has_been_queued_is_written_before_the_next_query_and_with_the_commit()
    {
        await using var app = await ApplicationHost.StartAsync(server);
        await app.QueryAsync<int>("CREATE TABLE notes (text text)");

        await InSessionAsync(app, async session =>
        {
            await using var transaction = session.Begin();
            Write(session, "first");
            Write(session, null);
            (await CountAsync(session)).ShouldBe(2);

            Write(session, "third");
            await transaction.CommitAsync(Cancellation);
        });

        (await app.QueryAsync<string?>("SELECT text FROM notes")).ShouldBe(["first", null, "third"]);
    }

    [Fact]
    public async Task What_has_been_queued_disappears_with_its_transaction()
    {
        await using var app = await ApplicationHost.StartAsync(server);
        await app.QueryAsync<int>("CREATE TABLE notes (text text)");

        await InSessionAsync(app, async session =>
        {
            var happened = new List<string>();
            await using (session.Begin())
            {
                Write(session, "written and rolled back");
                await CountAsync(session);
                Write(session, "never sent");
                session.AfterCommit(() => happened.Add("rolled back"));
            }

            await using (var transaction = session.Begin())
            {
                session.AfterCommit(() => happened.Add("committed"));
                await transaction.CommitAsync(Cancellation);
            }

            (await CountAsync(session)).ShouldBe(0);
            happened.ShouldBe(["committed"]);
        });
    }

    /// <summary>It would get lost without anybody noticing.</summary>
    [Fact]
    public async Task Without_a_transaction_nothing_can_be_queued()
    {
        await using var app = await ApplicationHost.StartAsync(server);

        await InSessionAsync(app, session =>
        {
            Should.Throw<InvalidOperationException>(() => session.Enqueue("SELECT @Text", new { Text = "lost" }));
            return Task.CompletedTask;
        });
    }

    /// <summary>Somebody who signs in reads their account, and then a password is compared for a long time.</summary>
    [Fact]
    public async Task Whoever_is_not_in_a_transaction_does_not_keep_a_connection()
    {
        await using var app = await ApplicationHost.StartAsync(server, maxConnections: 1);

        await InSessionAsync(app, async first =>
        {
            await first.QueryAsync<int>("SELECT 1", null, Cancellation);

            // The first one is still there. If it had kept the only connection, this would wait for it forever.
            await InSessionAsync(app, second => second.QueryAsync<int>("SELECT 1", null, Cancellation))
                .WaitAsync(Patience, Cancellation);
        });
    }

    /// <summary>Planning a statement often takes longer than running it.</summary>
    [Fact]
    public async Task A_statement_is_prepared_once_whether_or_not_all_its_values_are_there()
    {
        await using var app = await ApplicationHost.StartAsync(server, maxConnections: 1);
        await app.QueryAsync<int>("CREATE TABLE notes (text text)");

        await InSessionAsync(app, async session =>
        {
            await using var transaction = session.Begin();
            for (var i = 0; i < 20; i++)
            {
                Write(session, i % 2 == 0 ? "a text" : null);
                await transaction.FlushAsync(Cancellation);
            }

            var uses = await session.QueryAsync<long>(
                "SELECT generic_plans + custom_plans FROM pg_prepared_statements WHERE statement LIKE 'INSERT INTO notes%'",
                null,
                Cancellation);
            uses.ShouldHaveSingleItem().ShouldBeGreaterThan(10);
        });
    }

    private static void Write(DbSession session, string? text) =>
        session.Enqueue("INSERT INTO notes (text) VALUES (@Text)", new { Text = text });

    private static async Task<long> CountAsync(DbSession session) =>
        (await session.QueryAsync<long>("SELECT count(*) FROM notes", null, Cancellation)).Single();

    private static Task<bool> InSessionAsync(ApplicationHost app, Func<DbSession, Task> action) =>
        app.InScopeAsync(async services =>
        {
            await action(services.GetRequiredService<DbSession>());
            return true;
        });
}
