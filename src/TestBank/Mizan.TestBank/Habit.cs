namespace Mizan.TestBank;

/// <summary>
/// What a bank can do to those who depend on it. When it has to pay, the last four digits of the account decide. When a
/// customer pays, they choose it on the payment page. So every test can have what it needs without getting in the way of
/// another one.
/// </summary>
public enum Habit
{
    /// <summary>Pays, and reports it.</summary>
    Reliable,

    /// <summary>…0002: takes the order, and finds out later that the account is closed.</summary>
    Closed,

    /// <summary>…0003: takes the order, but the connection breaks before anybody hears that.</summary>
    LosesAnswer,

    /// <summary>…0004: pays, and its report never arrives.</summary>
    LosesReport,

    /// <summary>…0005: pays, and reports it twice.</summary>
    ReportsTwice,

    /// <summary>…0006: refuses the order at once, because the account is in somebody else's name.</summary>
    ChecksName,

    /// <summary>…0007: pays twice. Its report does not say so, but its statement does.</summary>
    PaysTwice,

    /// <summary>Has got the money, and says so to nobody. It only stands on the statement.</summary>
    KeepsSilent,

    /// <summary>Says that it has got the money. But on the statement there is nothing.</summary>
    OnlyPromises,
}

public static class Habits
{
    public static Habit Of(string iban) => iban[^4..] switch
    {
        "0002" => Habit.Closed,
        "0003" => Habit.LosesAnswer,
        "0004" => Habit.LosesReport,
        "0005" => Habit.ReportsTwice,
        "0006" => Habit.ChecksName,
        "0007" => Habit.PaysTwice,
        _ => Habit.Reliable,
    };
}
