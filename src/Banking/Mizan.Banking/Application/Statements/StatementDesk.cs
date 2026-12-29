using System.Text.Json;
using Mizan.Banking.Application.Messages;
using Mizan.Banking.Domain;
using Mizan.Banking.Domain.Statements;
using Mizan.UseCases;
using Mizan.UseCases.Messaging;

namespace Mizan.Banking.Application.Statements;

/// <summary>
/// Fetches what the bank has booked on a day, and passes it on to the ledger, which compares it with its own books. What
/// the bank has forgotten to report is found out on this occasion, too.
/// </summary>
internal sealed class StatementDesk(
    IStatementQueue queue,
    IBankDays days,
    IBank bank,
    IInbox inbox,
    IMessageSender messages,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
    : BankDesk<QueuedDay, IReadOnlyList<AccountStatement>>(unitOfWork, clock)
{
    protected override Task<QueuedDay?> ClaimNextAsync(
        DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken) =>
        queue.ClaimNextAsync(now, until, cancellationToken);

    protected override Task<IReadOnlyList<AccountStatement>> AskAsync(QueuedDay matter, CancellationToken cancellationToken) =>
        bank.GetStatementsAsync(matter.Day, cancellationToken);

    protected override async Task RememberAsync(
        QueuedDay matter, IReadOnlyList<AccountStatement> answer, CancellationToken cancellationToken)
    {
        var day = await days.GetCurrentForUpdateAsync(cancellationToken);
        if (day.Day != matter.Day)
        {
            // Somebody else was faster.
            return;
        }

        foreach (var part in answer.SelectMany(statement => RecordStatement.PartsOf(statement, day.CountLines(statement))))
        {
            messages.Send(part, new MessageContext(Guid.CreateVersion7(Now), Now));
        }

        await MakeUpForForgottenReportsAsync(answer, cancellationToken);

        var next = day.Learn(answer, Now);
        await days.UpdateAsync(day, cancellationToken);
        if (next is not null)
        {
            await days.AddAsync(next, cancellationToken);
        }
    }

    protected override async Task RememberSilenceAsync(QueuedDay matter, CancellationToken cancellationToken)
    {
        var day = await days.GetCurrentForUpdateAsync(cancellationToken);
        if (day.Day == matter.Day)
        {
            day.WaitLonger(Now);
            await days.UpdateAsync(day, cancellationToken);
        }
    }

    /// <summary>
    /// Does as if the bank had reported them. So each is handled on its own, and one that causes trouble does not stop the
    /// others.
    /// </summary>
    private async Task MakeUpForForgottenReportsAsync(
        IReadOnlyList<AccountStatement> statements, CancellationToken cancellationToken)
    {
        // Money can come and be taken back again on the same day. Then nothing has been paid.
        var paid = statements.SelectMany(statement => statement.Lines)
            .Where(line => line.Reference is not null)
            .GroupBy(line => line.Reference!.Value, line => line.Amount)
            .ToDictionary(lines => lines.Key, lines => lines.Sum());

        foreach (var payment in await queue.FindUnreportedAsync(paid.Keys, cancellationToken))
        {
            object? report = (payment.IsTopUp, paid[payment.Reference]) switch
            {
                (true, > 0) => new PaymentSucceeded(payment.Reference),
                (false, < 0) => new TransferExecuted(payment.Reference),
                _ => null,
            };

            if (report is not null)
            {
                await inbox.ReceiveAsync(
                    MessageNameAttribute.Of(report.GetType()),
                    JsonSerializer.Serialize(report, JsonSerializerOptions.Web),
                    new MessageContext(Guid.CreateVersion7(Now), Now),
                    cancellationToken);
            }
        }
    }
}
