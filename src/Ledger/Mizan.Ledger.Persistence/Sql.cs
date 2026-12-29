using Mizan.Database;

namespace Mizan.Ledger.Persistence;

/// <summary>
/// Every SQL statement the application runs, by name. The statements themselves live in the Sql folder,
/// where editors can highlight them, database tools can run them and reviews can read them.
/// </summary>
internal static class Sql
{
    private static readonly SqlFolder Folder = new(typeof(Sql));

    internal static class Users
    {
        public static readonly string FindByEmail = Folder.Read("Users.FindByEmail");
        public static readonly string Get = Folder.Read("Users.Get");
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
        public static readonly string FindFollowUp = Folder.Read("Ledger.FindFollowUp");
        public static readonly string GetEntries = Folder.Read("Ledger.GetEntries");
        public static readonly string GetHouseAccounts = Folder.Read("Ledger.GetHouseAccounts");
        public static readonly string GetSentSince = Folder.Read("Ledger.GetSentSince");
        public static readonly string GetTransaction = Folder.Read("Ledger.GetTransaction");
        public static readonly string InsertEntries = Folder.Read("Ledger.InsertEntries");
        public static readonly string InsertTransaction = Folder.Read("Ledger.InsertTransaction");
    }

    internal static class Bank
    {
        public static readonly string CloseBooks = Folder.Read("Bank.CloseBooks");
        public static readonly string FindDifference = Folder.Read("Bank.FindDifference");
        public static readonly string GetAgreement = Folder.Read("Bank.GetAgreement");
        public static readonly string InsertExplanation = Folder.Read("Bank.InsertExplanation");
        public static readonly string MarkKnown = Folder.Read("Bank.MarkKnown");
        public static readonly string RecordLines = Folder.Read("Bank.RecordLines");
        public static readonly string RememberNewest = Folder.Read("Bank.RememberNewest");
    }

    internal static class Operations
    {
        public static readonly string GetBankAccounts = Folder.Read("Operations.GetBankAccounts");
        public static readonly string GetBankDifferences = Folder.Read("Operations.GetBankDifferences");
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
}
