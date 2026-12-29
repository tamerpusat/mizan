using Mizan.Ledger.Domain.Bank;
using Mizan.SharedKernel;
using Mizan.UseCases.Messaging;

namespace Mizan.Ledger.Application.Messages;

/// <summary>Keeps what the bank has booked. From then on, whoever looks sees whether the ledger says the same.</summary>
internal sealed class RecordStatementHandler(IBankBooks bank, ClockTolerance tolerance)
    : IMessageHandler<RecordStatementMessage>
{
    public async Task HandleAsync(
        RecordStatementMessage message, MessageContext context, CancellationToken cancellationToken)
    {
        var currency = Currency.FromCode(message.Currency).Value;
        BankLine[] lines =
        [
            .. message.Lines.Select(line => new BankLine(
                line.Id, line.Reference, Money.Of(line.Amount, currency), line.BookedAt, line.Text)),
        ];

        // The parts of a long statement can overtake each other. So it is not the last one that closes the books, but the one
        // that arrives last.
        var isComplete = await bank.RecordAsync(
            new BankStatement(currency, message.Until - tolerance.Value, message.LinesInAll, lines), cancellationToken);
        if (isComplete)
        {
            await bank.CloseAsync(currency, cancellationToken);
        }
    }
}

/// <param name="Value">
/// By how much the clock of the bank may differ from the one here. What was booked shortly before the end of a statement is
/// not missed on it, but expected on the next.
/// </param>
public sealed record ClockTolerance(TimeSpan Value);
