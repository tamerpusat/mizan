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

    internal static class Statements
    {
        public static readonly string ClaimNext = Folder.Read("Statements.ClaimNext");
        public static readonly string FindUnreported = Folder.Read("Statements.FindUnreported");
        public static readonly string GetCurrentForUpdate = Folder.Read("Statements.GetCurrentForUpdate");
        public static readonly string InsertDay = Folder.Read("Statements.InsertDay");
        public static readonly string UpdateDay = Folder.Read("Statements.UpdateDay");
    }

    internal static class TopUps
    {
        public static readonly string ClaimNext = Folder.Read("TopUps.ClaimNext");
        public static readonly string Get = Folder.Read("TopUps.Get");
        public static readonly string GetForUpdate = Folder.Read("TopUps.GetForUpdate");
        public static readonly string Insert = Folder.Read("TopUps.Insert");
        public static readonly string Update = Folder.Read("TopUps.Update");
    }

    internal static class Wallets
    {
        public static readonly string Find = Folder.Read("Wallets.Find");
        public static readonly string Learn = Folder.Read("Wallets.Learn");
    }
}
