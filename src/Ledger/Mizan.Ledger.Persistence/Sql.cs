using Mizan.Database;

namespace Mizan.Ledger.Persistence;

/// <summary>
/// Every SQL statement the application runs, by name. The statements themselves live in the Sql folder,
/// where editors can highlight them, database tools can run them and reviews can read them.
/// </summary>
internal static class Sql
{
    private static readonly SqlFolder Folder = new(typeof(Sql).Assembly);

    internal static class Users
    {
        public static readonly string FindByEmail = Folder.Read("Users.FindByEmail");
        public static readonly string Insert = Folder.Read("Users.Insert");
    }

    internal static class Wallets
    {
        public static readonly string FindIdByNumber = Folder.Read("Wallets.FindIdByNumber");
        public static readonly string GetByOwner = Folder.Read("Wallets.GetByOwner");
        public static readonly string GetForUpdate = Folder.Read("Wallets.GetForUpdate");
        public static readonly string GetStatement = Folder.Read("Wallets.GetStatement");
        public static readonly string Insert = Folder.Read("Wallets.Insert");
        public static readonly string IsOwnedBy = Folder.Read("Wallets.IsOwnedBy");
        public static readonly string Update = Folder.Read("Wallets.Update");
    }

    internal static class Ledger
    {
        public static readonly string GetEntries = Folder.Read("Ledger.GetEntries");
        public static readonly string GetSentSince = Folder.Read("Ledger.GetSentSince");
        public static readonly string GetSettlementAccountId = Folder.Read("Ledger.GetSettlementAccountId");
        public static readonly string GetTransaction = Folder.Read("Ledger.GetTransaction");
        public static readonly string InsertEntries = Folder.Read("Ledger.InsertEntries");
        public static readonly string InsertTransaction = Folder.Read("Ledger.InsertTransaction");
        public static readonly string IsReversed = Folder.Read("Ledger.IsReversed");
    }

    internal static class Operations
    {
        public static readonly string GetRecentTransactions = Folder.Read("Operations.GetRecentTransactions");
        public static readonly string GetTransactionsOfWallet = Folder.Read("Operations.GetTransactionsOfWallet");
        public static readonly string GetTrialBalance = Folder.Read("Operations.GetTrialBalance");
    }

    internal static class Idempotency
    {
        public static readonly string Get = Folder.Read("Idempotency.Get");
        public static readonly string Reserve = Folder.Read("Idempotency.Reserve");
        public static readonly string SaveResponse = Folder.Read("Idempotency.SaveResponse");
    }

    internal static class Outbox
    {
        public static readonly string Delete = Folder.Read("Outbox.Delete");
        public static readonly string GetBacklog = Folder.Read("Outbox.GetBacklog");
        public static readonly string Insert = Folder.Read("Outbox.Insert");
        public static readonly string LockNext = Folder.Read("Outbox.LockNext");
        public static readonly string RecordFailure = Folder.Read("Outbox.RecordFailure");
    }

    internal static class Notifications
    {
        public static readonly string GetLatest = Folder.Read("Notifications.GetLatest");
        public static readonly string InsertForOwner = Folder.Read("Notifications.InsertForOwner");
    }
}
