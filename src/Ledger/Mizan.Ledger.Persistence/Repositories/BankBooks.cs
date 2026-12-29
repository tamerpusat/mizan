using Mizan.Database;
using Mizan.Ledger.Domain.Bank;
using Mizan.SharedKernel;

namespace Mizan.Ledger.Persistence.Repositories;

internal sealed class BankBooks(DbSession session) : IBankBooks
{
    public Task<bool> RecordAsync(BankStatement statement, CancellationToken cancellationToken)
    {
        var (lines, account) = (statement.Lines, new { Currency = statement.Currency.Code });
        session.Enqueue(
            Sql.Bank.RememberNewest,
            new { account.Currency, Until = statement.Until.ToUniversalTime(), statement.LinesInAll });
        session.Enqueue(
            Sql.Bank.RecordLines,
            new
            {
                account.Currency,
                Ids = lines.Select(line => line.Id).ToArray(),
                References = lines.Select(line => line.Reference).ToArray(),
                Amounts = lines.Select(line => line.Amount.Amount).ToArray(),
                BookedAt = lines.Select(line => line.BookedAt.ToUniversalTime()).ToArray(),
                Texts = lines.Select(line => line.Text).ToArray(),
            });
        return session.QuerySingleOrDefaultAsync<bool>(Sql.Bank.MarkKnown, account, cancellationToken);
    }

    public Task CloseAsync(Currency currency, CancellationToken cancellationToken)
    {
        session.Enqueue(Sql.Bank.CloseBooks, new { Currency = currency.Code });
        return Task.CompletedTask;
    }

    public async Task<BankDifference?> FindDifferenceAsync(Guid reference, CancellationToken cancellationToken) =>
        (await session.QuerySingleOrDefaultAsync<DifferenceRow>(
            Sql.Bank.FindDifference, new { Reference = reference }, cancellationToken))?.ToDifference(reference);

    public Task AddAsync(Explanation explanation, CancellationToken cancellationToken)
    {
        session.Enqueue(
            Sql.Bank.InsertExplanation,
            new
            {
                Currency = explanation.Difference.AtBank.Currency.Code,
                explanation.Difference.Reference,
                AtBank = explanation.Difference.AtBank.Amount,
                InLedger = explanation.Difference.InLedger.Amount,
                explanation.Note,
                explanation.ExplainedBy,
                explanation.ExplainedAt,
            });
        return Task.CompletedTask;
    }

    private sealed record DifferenceRow(string Currency, decimal AtBank, decimal InLedger)
    {
        public BankDifference ToDifference(Guid reference)
        {
            var currency = SharedKernel.Currency.FromCode(Currency).Value;
            return new BankDifference(reference, Money.Of(AtBank, currency), Money.Of(InLedger, currency));
        }
    }
}
