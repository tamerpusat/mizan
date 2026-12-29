using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Mizan.Banking.Domain.Statements;
using Mizan.SharedKernel;

namespace Mizan.Banking.Infrastructure;

/// <summary>
/// Reads the statements that banks give to companies: camt.053, a message of ISO 20022. There is a lot more in it. Here is only
/// what it takes to find our own payments again.
/// </summary>
internal static class StatementReader
{
    /// <summary>The number of the version follows. Banks do not agree on one, and here it makes no difference.</summary>
    private const string Family = "urn:iso:std:iso:20022:tech:xsd:camt.053.001.";

    private static readonly XmlReaderSettings Settings = new()
    {
        Async = true,
        DtdProcessing = DtdProcessing.Prohibit,

        // Some banks write everything in one line, and others put every element in a line of its own.
        IgnoreWhitespace = true,
    };

    /// <exception cref="FormatException">It is not what it should be, or something is missing.</exception>
    /// <exception cref="XmlException">It is not even XML.</exception>
    public static async Task<IReadOnlyList<AccountStatement>> ReadAsync(Stream content, CancellationToken cancellationToken)
    {
        using var reader = XmlReader.Create(content, Settings);
        var document = (await XDocument.LoadAsync(reader, LoadOptions.None, cancellationToken)).Root!;
        if (!document.Name.NamespaceName.StartsWith(Family, StringComparison.Ordinal))
        {
            throw new FormatException($"This is no statement, but {document.Name}.");
        }

        AccountStatement[] statements = [.. document.Descendants(document.Name.Namespace + "Stmt").Select(ReadStatement)];
        return (statements.Length, statements.DistinctBy(statement => statement.Currency).Count()) switch
        {
            (0, _) => throw new FormatException("There is no statement in it."),
            var (all, accounts) when accounts < all => throw new FormatException("There are two for the same account."),
            _ => statements,
        };
    }

    private static AccountStatement ReadStatement(XElement statement)
    {
        var currency = Currency.FromCode(Text(statement, "Acct", "Ccy"));
        if (currency.IsFailure)
        {
            throw new FormatException("There is an account in a currency that nobody here knows.");
        }

        // Some banks also write down what has moved no money, such as interest when there is none.
        StatementLine[] lines = [.. All(statement, "Ntry").Where(IsBooked).Select(ReadLine).Where(line => line.Amount != 0)];
        if (lines.DistinctBy(line => line.Id).Count() < lines.Length)
        {
            throw new FormatException("Two lines have the same number, so nobody could tell them apart later.");
        }

        // If the day is not over, there is only a balance for the time being.
        var closing = FindBalance(statement, "CLBD") ?? FindBalance(statement, "ITBD");
        if (FindBalance(statement, "OPBD") + lines.Sum(line => line.Amount) != closing || closing is null)
        {
            throw new FormatException("The lines do not add up to the balance, so some of them must be missing.");
        }

        return new AccountStatement(currency.Value, Time(statement, "FrToDt", "ToDtTm"), lines);
    }

    private static decimal? FindBalance(XElement statement, string type) => All(statement, "Bal")
        .Where(balance => Find(balance, "Tp", "CdOrPrtry", "Cd")?.Value == type)
        .Select(ReadAmount)
        .Cast<decimal?>()
        .FirstOrDefault();

    /// <summary>The bank also mentions what it is only going to book.</summary>
    private static bool IsBooked(XElement entry) => Text(entry, "Sts") == "BOOK";

    private static StatementLine ReadLine(XElement entry) => new(
        Text(entry, "AcctSvcrRef"),
        Guid.TryParse(Find(entry, "NtryDtls", "TxDtls", "Refs", "EndToEndId")?.Value, out var reference) ? reference : null,
        ReadAmount(entry),
        Time(entry, "BookgDt", "DtTm"),
        (Find(entry, "NtryDtls", "TxDtls", "RmtInf", "Ustrd") ?? Find(entry, "AddtlNtryInf"))?.Value);

    /// <summary>The sign has a field of its own.</summary>
    private static decimal ReadAmount(XElement parent)
    {
        var amount = decimal.Parse(Text(parent, "Amt"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        return Text(parent, "CdtDbtInd") == "DBIT" ? -amount : amount;
    }

    private static DateTimeOffset Time(XElement parent, params string[] path) =>
        XmlConvert.ToDateTimeOffset(Text(parent, path)).ToUniversalTime();

    private static string Text(XElement parent, params string[] path) =>
        Find(parent, path)?.Value.Trim() ?? throw new FormatException($"{string.Join('/', path)} is missing.");

    private static XElement? Find(XElement parent, params string[] path) =>
        path.Aggregate((XElement?)parent, (element, name) => element?.Element(element.Name.Namespace + name));

    private static IEnumerable<XElement> All(XElement parent, string name) => parent.Elements(parent.Name.Namespace + name);
}
