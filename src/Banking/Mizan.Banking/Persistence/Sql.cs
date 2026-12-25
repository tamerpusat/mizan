using Mizan.Database;

namespace Mizan.Banking.Persistence;

/// <summary>Every statement of this service. The names match the files in the folder "Sql".</summary>
internal static class Sql
{
    private static readonly SqlFolder Folder = new(typeof(Sql));

    internal static class Payouts
    {
        public static readonly string ClaimNext = Folder.Read("Payouts.ClaimNext");
        public static readonly string GetBacklog = Folder.Read("Payouts.GetBacklog");
        public static readonly string GetForUpdate = Folder.Read("Payouts.GetForUpdate");
        public static readonly string Insert = Folder.Read("Payouts.Insert");
        public static readonly string Update = Folder.Read("Payouts.Update");
    }
}
