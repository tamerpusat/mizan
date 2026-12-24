using Mizan.SharedKernel;

namespace Mizan.Ledger.Domain.Transactions;

public static class MoneyErrors
{
    public static readonly Error NotPositive =
        Error.Validation("Money.NotPositive", "The amount must be greater than zero.");

    public static readonly Error TooManyDecimals =
        Error.Validation("Money.TooManyDecimals", "The amount can have at most two decimal places.");

    public static readonly Error UnsupportedCurrency =
        Error.Validation("Money.UnsupportedCurrency", "This currency is not supported.");
}
