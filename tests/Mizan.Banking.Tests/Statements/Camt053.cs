using System.Globalization;

namespace Mizan.Banking.Tests.Statements;

/// <summary>
/// A statement in the form in which banks send it, written by hand and not by any code of the application. Whatever is of no
/// interest here is in it as well, because it is in real ones, too.
/// </summary>
internal static class Camt053
{
    /// <summary>A movement: how much, and what we or the bank say about it.</summary>
    public sealed record Entry(decimal Amount, string? Reference = null, string? Text = null, string Status = "BOOK")
    {
        public string Id { get; init; } = $"{Guid.NewGuid():N}";
    }

    public static string Write(
        DateTimeOffset until, IEnumerable<Entry> entries, string currency = "TRY", decimal opening = 100, decimal? closing = null)
    {
        var lines = entries.ToList();
        closing ??= opening + lines.Where(entry => entry.Status == "BOOK").Sum(entry => entry.Amount);

        return $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <Document xmlns="urn:iso:std:iso:20022:tech:xsd:camt.053.001.02">
              <BkToCstmrStmt>
                <GrpHdr><MsgId>4711</MsgId><CreDtTm>{until:O}</CreDtTm></GrpHdr>
                <Stmt>
                  <Id>S-1</Id>
                  <ElctrncSeqNb>12</ElctrncSeqNb>
                  <FrToDt>
                    <FrDtTm>2026-01-15T00:00:00+03:00</FrDtTm>
                    <ToDtTm>
                      {until:O}
                    </ToDtTm>
                  </FrToDt>
                  <Acct><Id><IBAN>TR330006100519786457841326</IBAN></Id><Ccy>{currency}</Ccy></Acct>
                  <Bal><Tp><CdOrPrtry><Cd>OPBD</Cd></CdOrPrtry></Tp>{Amount(opening, currency)}<Dt><Dt>2026-01-15</Dt></Dt></Bal>
                  <Bal><Tp><CdOrPrtry><Cd>CLBD</Cd></CdOrPrtry></Tp>{Amount(closing.Value, currency)}<Dt><Dt>2026-01-15</Dt></Dt></Bal>
                  <Bal><Tp><CdOrPrtry><Prtry>EVENING</Prtry></CdOrPrtry></Tp>{Amount(7, currency)}<Dt><Dt>2026-01-15</Dt></Dt></Bal>
                  <Bal><Tp><CdOrPrtry><Cd>FWAV</Cd></CdOrPrtry></Tp>{Amount(8, currency)}<Dt><Dt>2026-01-16</Dt></Dt></Bal>
                  <Bal><Tp><CdOrPrtry><Cd>FWAV</Cd></CdOrPrtry></Tp>{Amount(9, currency)}<Dt><Dt>2026-01-17</Dt></Dt></Bal>
                  {string.Concat(lines.Select(entry => Write(entry, currency)))}
                </Stmt>
              </BkToCstmrStmt>
            </Document>
            """;
    }

    private static string Write(Entry entry, string currency) =>
        $"""
        <Ntry>
          <NtryRef>1</NtryRef>
          {Amount(entry.Amount, currency)}
          <Sts>{entry.Status}</Sts>
          <BookgDt><DtTm>2026-01-15T10:30:00+03:00</DtTm></BookgDt>
          <ValDt><Dt>2026-01-15</Dt></ValDt>
          <AcctSvcrRef>{entry.Id}</AcctSvcrRef>
          <NtryDtls><TxDtls>
            <Refs><MsgId>9</MsgId>{(entry.Reference is null ? string.Empty : $"<EndToEndId>{entry.Reference}</EndToEndId>")}</Refs>
            {(entry.Text is null ? string.Empty : $"<RmtInf><Ustrd>{entry.Text}</Ustrd></RmtInf>")}
          </TxDtls></NtryDtls>
        </Ntry>
        """;

    private static string Amount(decimal amount, string currency) => string.Create(
        CultureInfo.InvariantCulture,
        $"""<Amt Ccy="{currency}">{Math.Abs(amount):0.00}</Amt><CdtDbtInd>{(amount < 0 ? "DBIT" : "CRDT")}</CdtDbtInd>""");
}
