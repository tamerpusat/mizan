using Mizan.Database;

namespace Mizan.Risk.Persistence;

/// <summary>Every statement of this service. The names match the files in the folder "Sql".</summary>
internal static class Sql
{
    private static readonly SqlFolder Folder = new(typeof(Sql));

    internal static class Cases
    {
        public static readonly string FindOpen = Folder.Read("Cases.FindOpen");
        public static readonly string Get = Folder.Read("Cases.Get");
        public static readonly string GetOpen = Folder.Read("Cases.GetOpen");
        public static readonly string Insert = Folder.Read("Cases.Insert");
        public static readonly string Update = Folder.Read("Cases.Update");
    }

    internal static class Movements
    {
        public static readonly string ForgetAll = Folder.Read("Movements.ForgetAll");
        public static readonly string ForgetOld = Folder.Read("Movements.ForgetOld");
        public static readonly string GetActivity = Folder.Read("Movements.GetActivity");
        public static readonly string Insert = Folder.Read("Movements.Insert");
    }

    internal static class Wallets
    {
        public static readonly string HoldBoth = Folder.Read("Wallets.HoldBoth");
        public static readonly string HoldForCase = Folder.Read("Wallets.HoldForCase");
    }
}
