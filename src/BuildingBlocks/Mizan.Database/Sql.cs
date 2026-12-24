namespace Mizan.Database;

internal static class Sql
{
    private static readonly SqlFolder Folder = new(typeof(Sql).Assembly);

    internal static class Health
    {
        public static readonly string Ping = Folder.Read("Health.Ping");
    }

    internal static class Migrations
    {
        public static readonly string AcquireLock = Folder.Read("Migrations.AcquireLock");
    }
}
