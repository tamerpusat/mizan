namespace Mizan.Ledger.Domain.Users;

public enum UserRole
{
    Customer,

    /// <summary>Back-office staff: can read the trial balance, freeze wallets and reverse transactions.</summary>
    Operator,
}
