using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Bank;

public static class BankErrors
{
    public static readonly Error NoDifference =
        Error.NotFound("Bank.NoDifference", "The bank and the ledger agree about this by now.");

    public static readonly Error NotMissing =
        Error.BusinessRule("Bank.NotMissing", "According to the bank, this money is not missing.");
}
