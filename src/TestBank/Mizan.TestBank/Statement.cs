using System.Xml;
using System.Xml.Linq;

namespace Mizan.TestBank;

/// <summary>
/// The books of a day, in the form in which banks give them to companies: camt.053, a message of ISO 20022. There is room for a
/// lot more in it than there is to say here.
/// </summary>
public static class Statement
{
    private const string Mizan = "Mizan";

    private static readonly XNamespace Camt = "urn:iso:std:iso:20022:tech:xsd:camt.053.001.08";

    /// <summary>Turkey has given up summer time.</summary>
    private static readonly TimeSpan Istanbul = TimeSpan.FromHours(3);

    /// <summary>The accounts that Mizan has here, one for every currency.</summary>
    private static readonly (string Currency, string Iban)[] Accounts =
    [
        ("TRY", "TR400099900000000000100001"),
        ("USD", "TR130099900000000000100002"),
        ("EUR", "TR830099900000000000100003"),
        ("GBP", "TR560099900000000000100004"),
    ];

    /// <returns>Null if the day has not begun. If it is not over, the statement goes as far as there is something to say.</returns>
    public static XDocument? Of(DateOnly day, IReadOnlyCollection<Movement> movements, DateTimeOffset now)
    {
        var begin = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), Istanbul);
        var end = begin.AddDays(1);
        if (now < begin)
        {
            return null;
        }

        var until = now < end ? now : end;
        return new XDocument(new XElement(
            Camt + "Document",
            new XElement(
                Camt + "BkToCstmrStmt",
                new XElement(
                    Camt + "GrpHdr",
                    new XElement(Camt + "MsgId", $"{day:yyyyMMdd}-{now.ToUnixTimeMilliseconds()}"),
                    new XElement(Camt + "CreDtTm", Format(now))),
                Accounts.Select(account => Of(account.Currency, account.Iban, begin, until, isOver: until == end, movements)))));
    }

    private static XElement Of(
        string currency, string iban, DateTimeOffset begin, DateTimeOffset until, bool isOver, IEnumerable<Movement> movements)
    {
        var own = movements.Where(movement => movement.Currency == currency && movement.BookedAt < until).ToList();
        var entries = own.Where(movement => movement.BookedAt >= begin).ToList();
        var closing = own.Sum(movement => movement.Amount);

        return new XElement(
            Camt + "Stmt",
            new XElement(Camt + "Id", $"{currency}-{begin:yyyyMMdd}"),
            new XElement(
                Camt + "FrToDt",
                new XElement(Camt + "FrDtTm", Format(begin)),
                new XElement(Camt + "ToDtTm", Format(until))),
            new XElement(
                Camt + "Acct",
                new XElement(Camt + "Id", new XElement(Camt + "IBAN", iban)),
                new XElement(Camt + "Ccy", currency),
                new XElement(Camt + "Ownr", new XElement(Camt + "Nm", Mizan))),
            Balance("OPBD", closing - entries.Sum(movement => movement.Amount), currency, begin),
            Balance(isOver ? "CLBD" : "ITBD", closing, currency, begin),
            entries.Select(Entry));
    }

    /// <param name="type">What was there in the beginning, in the end, or at the moment.</param>
    private static XElement Balance(string type, decimal amount, string currency, DateTimeOffset day) => new(
        Camt + "Bal",
        new XElement(Camt + "Tp", new XElement(Camt + "CdOrPrtry", new XElement(Camt + "Cd", type))),
        Amount(amount, currency),
        new XElement(Camt + "Dt", new XElement(Camt + "Dt", $"{day:yyyy-MM-dd}")));

    private static XElement Entry(Movement movement) => new(
        Camt + "Ntry",
        Amount(movement.Amount, movement.Currency),
        new XElement(Camt + "Sts", new XElement(Camt + "Cd", "BOOK")),
        new XElement(Camt + "BookgDt", new XElement(Camt + "DtTm", Format(movement.BookedAt))),
        new XElement(Camt + "AcctSvcrRef", $"{movement.Id:N}"),
        new XElement(
            Camt + "BkTxCd",
            new XElement(
                Camt + "Domn",
                new XElement(Camt + "Cd", "PMNT"),
                new XElement(
                    Camt + "Fmly",
                    new XElement(Camt + "Cd", movement.Amount > 0 ? "RCDT" : "ICDT"),
                    new XElement(Camt + "SubFmlyCd", "DMCT")))),
        new XElement(
            Camt + "NtryDtls",
            new XElement(
                Camt + "TxDtls",
                // Without the hyphens, because there is only room for 35 characters.
                new XElement(Camt + "Refs", new XElement(Camt + "EndToEndId", $"{movement.Reference:N}")))));

    /// <summary>The sign has a field of its own.</summary>
    private static object[] Amount(decimal amount, string currency) =>
    [
        new XElement(Camt + "Amt", new XAttribute("Ccy", currency), XmlConvert.ToString(Math.Abs(amount))),
        new XElement(Camt + "CdtDbtInd", amount < 0 ? "DBIT" : "CRDT"),
    ];

    private static string Format(DateTimeOffset time) => XmlConvert.ToString(time.ToOffset(Istanbul));
}
