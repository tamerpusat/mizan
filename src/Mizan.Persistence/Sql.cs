namespace Mizan.Persistence;

/// <summary>
/// Every SQL statement the application runs, by name. The statements themselves live in the Sql folder,
/// where editors can highlight them, database tools can run them and reviews can read them.
/// </summary>
internal static class Sql
{
    internal static class Users
    {
        public static readonly string FindByEmail = SqlFile.Read("Users.FindByEmail");
        public static readonly string Insert = SqlFile.Read("Users.Insert");
    }

    internal static class Wallets
    {
        public static readonly string FindIdByNumber = SqlFile.Read("Wallets.FindIdByNumber");
        public static readonly string GetByOwner = SqlFile.Read("Wallets.GetByOwner");
        public static readonly string GetForUpdate = SqlFile.Read("Wallets.GetForUpdate");
        public static readonly string GetOwnerName = SqlFile.Read("Wallets.GetOwnerName");
        public static readonly string GetStatement = SqlFile.Read("Wallets.GetStatement");
        public static readonly string Insert = SqlFile.Read("Wallets.Insert");
        public static readonly string IsOwnedBy = SqlFile.Read("Wallets.IsOwnedBy");
        public static readonly string Update = SqlFile.Read("Wallets.Update");
    }

    internal static class Ledger
    {
        public static readonly string GetEntries = SqlFile.Read("Ledger.GetEntries");
        public static readonly string GetSentSince = SqlFile.Read("Ledger.GetSentSince");
        public static readonly string GetSettlementAccountId = SqlFile.Read("Ledger.GetSettlementAccountId");
        public static readonly string GetTransaction = SqlFile.Read("Ledger.GetTransaction");
        public static readonly string InsertEntries = SqlFile.Read("Ledger.InsertEntries");
        public static readonly string InsertTransaction = SqlFile.Read("Ledger.InsertTransaction");
        public static readonly string IsReversed = SqlFile.Read("Ledger.IsReversed");
    }

    internal static class Health
    {
        public static readonly string Ping = SqlFile.Read("Health.Ping");
    }

    internal static class Migrations
    {
        public static readonly string AcquireLock = SqlFile.Read("Migrations.AcquireLock");
    }

    internal static class Operations
    {
        public static readonly string GetRecentTransactions = SqlFile.Read("Operations.GetRecentTransactions");
        public static readonly string GetTransactionsOfWallet = SqlFile.Read("Operations.GetTransactionsOfWallet");
        public static readonly string GetTrialBalance = SqlFile.Read("Operations.GetTrialBalance");
    }

    internal static class Idempotency
    {
        public static readonly string Get = SqlFile.Read("Idempotency.Get");
        public static readonly string Reserve = SqlFile.Read("Idempotency.Reserve");
        public static readonly string SaveResponse = SqlFile.Read("Idempotency.SaveResponse");
    }

    internal static class Outbox
    {
        public static readonly string Delete = SqlFile.Read("Outbox.Delete");
        public static readonly string GetBacklog = SqlFile.Read("Outbox.GetBacklog");
        public static readonly string Insert = SqlFile.Read("Outbox.Insert");
        public static readonly string LockNext = SqlFile.Read("Outbox.LockNext");
        public static readonly string RecordFailure = SqlFile.Read("Outbox.RecordFailure");
    }

    internal static class Notifications
    {
        public static readonly string GetLatest = SqlFile.Read("Notifications.GetLatest");
        public static readonly string InsertForOwner = SqlFile.Read("Notifications.InsertForOwner");
    }
}
