using Mizan.Database;

namespace Mizan.Notifications.Persistence;

/// <summary>Every statement of this service. The names match the files in the folder "Sql".</summary>
internal static class Sql
{
    private static readonly SqlFolder Folder = new(typeof(Sql));

    internal static class Notifications
    {
        public static readonly string GetLatest = Folder.Read("Notifications.GetLatest");
        public static readonly string Insert = Folder.Read("Notifications.Insert");
    }
}
