using System.Text;
using System.Xml;
using System.Xml.Linq;
using Mizan.Banking.Domain.Statements;
using Mizan.Banking.Infrastructure;
using Mizan.Banking.Tests.Statements;
using static Mizan.Banking.Tests.Statements.Camt053;

namespace Mizan.Banking.Tests.Infrastructure;

public sealed class StatementReaderTests
{
    private static readonly DateTimeOffset Midnight = new(2026, 1, 16, 0, 0, 0, TimeSpan.FromHours(3));

    [Fact]
    public async Task What_the_bank_has_booked_is_read_with_its_sign_and_our_reference()
    {
        var ours = Guid.NewGuid();
        Entry[] entries =
        [
            new(250.75m, $"{ours:N}"),
            new(-60, $"{ours:D}"),
            new(-25, Text: "Account fee"),
            new(80, "NOTPROVIDED", "Rent"),
        ];

        var statement = (await ReadAsync(Camt053.Write(Midnight, entries))).ShouldHaveSingleItem();

        (statement.Currency, statement.Until).ShouldBe((Currency.Try, Midnight.ToUniversalTime()));
        var bookedAt = new DateTimeOffset(2026, 1, 15, 7, 30, 0, TimeSpan.Zero);
        statement.Lines.ShouldBe(
        [
            new StatementLine(entries[0].Id, ours, 250.75m, bookedAt, null),
            new StatementLine(entries[1].Id, ours, -60, bookedAt, null),
            new StatementLine(entries[2].Id, null, -25, bookedAt, "Account fee"),
            new StatementLine(entries[3].Id, null, 80, bookedAt, "Rent"),
        ]);
    }

    /// <summary>
    /// Some banks write everything in one line, and others put every element in a line of its own. In newer versions, some of
    /// the elements are one level deeper.
    /// </summary>
    [Fact]
    public async Task It_makes_no_difference_how_the_bank_arranges_it()
    {
        var statement = Camt053.Write(Midnight, [new Entry(1), new Entry(-2)]);
        var newer = XDocument.Parse(statement
            .Replace("camt.053.001.02", "camt.053.001.08", StringComparison.Ordinal)
            .Replace("<Sts>BOOK</Sts>", "<Sts><Cd>BOOK</Cd></Sts>", StringComparison.Ordinal));

        var expected = (await ReadAsync(statement))[0].Lines;
        var inOneLine = await ReadAsync(newer.ToString(SaveOptions.DisableFormatting));
        var inManyLines = await ReadAsync(newer.ToString());

        expected.Count.ShouldBe(2);
        inOneLine[0].Lines.ShouldBe(expected);
        inManyLines[0].Lines.ShouldBe(expected);
    }

    [Fact]
    public async Task What_the_bank_is_only_going_to_book_does_not_count()
    {
        var statement = await ReadAsync(Camt053.Write(Midnight, [new Entry(10), new Entry(20, Status: "PDNG")]));

        statement[0].Lines.ShouldHaveSingleItem().Amount.ShouldBe(10);
    }

    /// <summary>Interest, for example, when there is none. The ledger does not book anything without an amount.</summary>
    [Fact]
    public async Task What_has_moved_no_money_does_not_count()
    {
        var statement = await ReadAsync(Camt053.Write(Midnight, [new Entry(10), new Entry(0, Text: "Interest")]));

        statement[0].Lines.ShouldHaveSingleItem().Amount.ShouldBe(10);
    }

    /// <summary>The ledger would take the second for the first one, which it knows already.</summary>
    [Fact]
    public async Task Two_lines_with_the_same_number_are_refused()
    {
        var line = new Entry(10);

        await Should.ThrowAsync<FormatException>(() => ReadAsync(Camt053.Write(Midnight, [line, line])));
    }

    /// <summary>Nobody could tell which of them says how much there is.</summary>
    [Fact]
    public async Task Two_statements_for_the_same_account_are_refused()
    {
        var statement = Camt053.Write(Midnight, [new Entry(10)]);
        var one = statement[statement.IndexOf("<Stmt>", StringComparison.Ordinal)..statement.IndexOf("</BkToCstmrStmt>", StringComparison.Ordinal)];

        await Should.ThrowAsync<FormatException>(
            () => ReadAsync(statement.Replace(one, one + one, StringComparison.Ordinal)));
        (await ReadAsync(statement.Replace(one, one + one.Replace("TRY", "EUR", StringComparison.Ordinal), StringComparison.Ordinal)))
            .Count.ShouldBe(2);
    }

    /// <summary>A line that is missing would look like money that is missing.</summary>
    [Fact]
    public async Task If_the_lines_do_not_add_up_the_statement_is_worth_nothing() =>
        await Should.ThrowAsync<FormatException>(() => ReadAsync(Camt053.Write(Midnight, [new Entry(10)], closing: 130)));

    [Theory]
    [InlineData("camt.053", "camt.054")]
    [InlineData("<Ccy>TRY</Ccy>", "<Ccy>XAU</Ccy>")]
    [InlineData("<Ccy>TRY</Ccy>", "")]
    [InlineData("AcctSvcrRef", "Other")]
    [InlineData("ToDtTm", "Other")]
    [InlineData("CLBD", "OTHR")]
    [InlineData("OPBD", "OTHR")]
    [InlineData("10.00", "ten")]
    [InlineData("Stmt>", "Other>")]
    public async Task What_nobody_understands_is_refused(string original, string changed)
    {
        var statement = Camt053.Write(Midnight, [new Entry(10)]);
        statement.ShouldContain(original);

        await Should.ThrowAsync<FormatException>(
            () => ReadAsync(statement.Replace(original, changed, StringComparison.Ordinal)));
    }

    /// <summary>With such a definition, a few lines can grow until they fill the memory, or bring in files from here.</summary>
    [Fact]
    public async Task What_is_no_harmless_XML_is_refused()
    {
        var statement = Camt053.Write(Midnight, []);
        var trap = statement.Replace("<Document ", """<!DOCTYPE x [<!ENTITY y "z">]><Document """, StringComparison.Ordinal);

        await Should.ThrowAsync<XmlException>(() => ReadAsync(trap));
        await Should.ThrowAsync<XmlException>(() => ReadAsync("nothing"));
    }

    private static async Task<IReadOnlyList<AccountStatement>> ReadAsync(string statement)
    {
        using var content = new MemoryStream(Encoding.UTF8.GetBytes(statement));
        return await StatementReader.ReadAsync(content, TestContext.Current.CancellationToken);
    }
}
