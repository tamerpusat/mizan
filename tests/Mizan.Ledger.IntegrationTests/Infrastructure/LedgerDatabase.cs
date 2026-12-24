using System.Reflection;
using Mizan.Database;
using Mizan.Messaging;

[assembly: AssemblyFixture(typeof(PostgresServer))]
[assembly: AssemblyFixture(typeof(BrokerServer))]

namespace Mizan.Ledger.IntegrationTests.Infrastructure;

internal static class LedgerDatabase
{
    private static readonly Assembly[] Scripts =
        [typeof(Persistence.DependencyInjection).Assembly, typeof(Messaging.DependencyInjection).Assembly];

    public static Task<string> CreateLedgerDatabaseAsync(this PostgresServer server) =>
        server.CreateMigratedDatabaseAsync(Scripts);

    public static DatabaseMigrator Migrator(string connectionString) =>
        PostgresServer.Migrator(connectionString, Scripts);
}
