using Mizan.Database;

namespace Mizan.Messaging;

/// <summary>Every statement of this project. The names match the files in the folder "Sql".</summary>
internal static class Sql
{
    private static readonly SqlFolder Folder = new(typeof(Sql));

    internal static class Outbox
    {
        public static readonly string Insert = Folder.Read("Outbox.Insert");
        public static readonly string LockNext = Folder.Read("Outbox.LockNext");
        public static readonly string Delete = Folder.Read("Outbox.Delete");
        public static readonly string MarkReturned = Folder.Read("Outbox.MarkReturned");
    }

    internal static class Inbox
    {
        public static readonly string Insert = Folder.Read("Inbox.Insert");
        public static readonly string LockNext = Folder.Read("Inbox.LockNext");
        public static readonly string MarkHandled = Folder.Read("Inbox.MarkHandled");
        public static readonly string RecordFailure = Folder.Read("Inbox.RecordFailure");
        public static readonly string DeleteHandledBefore = Folder.Read("Inbox.DeleteHandledBefore");
    }

    internal static class Monitoring
    {
        public static readonly string GetBacklog = Folder.Read("Monitoring.GetBacklog");
    }
}
