using Mizan.Domain.Ledger;
using Mizan.Persistence.Outbox;

namespace Mizan.Persistence.Repositories;

internal sealed class LedgerRepository(DbSession session, OutboxWriter outbox) : ILedgerRepository
{
    public async Task AddAsync(LedgerTransaction transaction, CancellationToken cancellationToken)
    {
        await session.ExecuteAsync(
            Sql.Ledger.InsertTransaction,
            new
            {
                transaction.Id,
                Type = transaction.Type.ToString(),
                Amount = transaction.Amount.Amount,
                Currency = transaction.Amount.Currency.Code,
                transaction.Description,
                transaction.InitiatedBy,
                transaction.ReversalOf,
                transaction.PostedAt,
            },
            cancellationToken);

        await session.ExecuteAsync(
            Sql.Ledger.InsertEntries,
            new
            {
                TransactionId = transaction.Id,
                Currency = transaction.Amount.Currency.Code,
                transaction.PostedAt,
                AccountIds = transaction.Entries.Select(entry => entry.AccountId).ToArray(),
                Amounts = transaction.Entries.Select(entry => entry.Amount.Amount).ToArray(),
                BalancesAfter = transaction.Entries.Select(entry => entry.BalanceAfter?.Amount).ToArray(),
            },
            cancellationToken);

        await outbox.WriteEventsAsync(transaction, cancellationToken);
    }

    public async Task<LedgerTransaction?> GetAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        var row = await session.QuerySingleOrDefaultAsync<TransactionRow>(
            Sql.Ledger.GetTransaction, new { Id = transactionId }, cancellationToken);
        if (row is null)
        {
            return null;
        }

        var entries = await session.QueryAsync<EntryRow>(
            Sql.Ledger.GetEntries, new { TransactionId = transactionId }, cancellationToken);

        var currency = Currency.FromCode(row.Currency).Value;
        return LedgerTransaction.Restore(
            row.Id,
            row.Type,
            Money.Of(row.Amount, currency),
            row.Description,
            row.InitiatedBy,
            row.ReversalOf,
            row.PostedAt,
            [.. entries.Select(entry => entry.ToEntry(currency))]);
    }

    public Task<bool> IsReversedAsync(Guid transactionId, CancellationToken cancellationToken) =>
        session.QuerySingleAsync<bool>(Sql.Ledger.IsReversed, new { Id = transactionId }, cancellationToken);

    public async Task<Money> GetSentSinceAsync(
        Guid walletId, Currency currency, DateTimeOffset since, CancellationToken cancellationToken)
    {
        var amount = await session.QuerySingleAsync<decimal>(
            Sql.Ledger.GetSentSince, new { WalletId = walletId, Since = since }, cancellationToken);

        return Money.Of(amount, currency);
    }

    public async Task<SettlementAccount> GetSettlementAccountAsync(
        Currency currency, CancellationToken cancellationToken)
    {
        var id = await session.QuerySingleAsync<Guid>(
            Sql.Ledger.GetSettlementAccountId, new { Currency = currency.Code }, cancellationToken);

        return new SettlementAccount(id, currency);
    }

    private sealed record TransactionRow(
        Guid Id,
        TransactionType Type,
        decimal Amount,
        string Currency,
        string? Description,
        Guid InitiatedBy,
        Guid? ReversalOf,
        DateTimeOffset PostedAt);

    private sealed record EntryRow(Guid AccountId, decimal Amount, decimal? BalanceAfter)
    {
        public LedgerEntry ToEntry(Currency currency) => new(
            AccountId,
            Money.Of(Amount, currency),
            BalanceAfter is { } balance ? Money.Of(balance, currency) : null);
    }
}
