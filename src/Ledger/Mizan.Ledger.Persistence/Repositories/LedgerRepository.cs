using Mizan.Database;
using Mizan.Ledger.Application.Messages;
using Mizan.Ledger.Domain.Transactions;
using Mizan.SharedKernel;

namespace Mizan.Ledger.Persistence.Repositories;

internal sealed class LedgerRepository(DbSession session, EventPublisher events) : ILedgerRepository
{
    public Task AddAsync(LedgerTransaction transaction, CancellationToken cancellationToken)
    {
        session.Enqueue(
            Sql.Ledger.InsertTransaction,
            new
            {
                transaction.Id,
                Type = transaction.Type.ToString(),
                Amount = transaction.Amount.Amount,
                Currency = transaction.Amount.Currency.Code,
                transaction.Description,
                transaction.InitiatedBy,
                transaction.FollowUpOf,
                transaction.PostedAt,
            });

        session.Enqueue(
            Sql.Ledger.InsertEntries,
            new
            {
                TransactionId = transaction.Id,
                Currency = transaction.Amount.Currency.Code,
                transaction.PostedAt,
                AccountIds = transaction.Entries.Select(entry => entry.AccountId).ToArray(),
                Amounts = transaction.Entries.Select(entry => entry.Amount.Amount).ToArray(),
                BalancesAfter = transaction.Entries.Select(entry => entry.BalanceAfter?.Amount).ToArray(),
            });

        events.Publish(transaction);
        return Task.CompletedTask;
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
            row.FollowUpOf,
            row.PostedAt,
            [.. entries.Select(entry => entry.ToEntry(currency))]);
    }

    public async Task<TransactionType?> FindFollowUpAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        var type = await session.QuerySingleOrDefaultAsync<string>(
            Sql.Ledger.FindFollowUp, new { Id = transactionId }, cancellationToken);

        return type is null ? null : Enum.Parse<TransactionType>(type);
    }

    public async Task<Money> GetSentSinceAsync(
        Guid walletId, Currency currency, DateTimeOffset since, CancellationToken cancellationToken)
    {
        var amount = await session.QuerySingleAsync<decimal>(
            Sql.Ledger.GetSentSince, new { WalletId = walletId, Since = since }, cancellationToken);

        return Money.Of(amount, currency);
    }

    public async Task<HouseAccounts> GetHouseAccountsAsync(Currency currency, CancellationToken cancellationToken)
    {
        var ids = await session.QuerySingleAsync<HouseAccountsRow>(
            Sql.Ledger.GetHouseAccounts, new { Currency = currency.Code }, cancellationToken);

        return new HouseAccounts(
            new SettlementAccount(ids.SettlementId, currency), new InTransitAccount(ids.InTransitId, currency));
    }

    private sealed record HouseAccountsRow(Guid SettlementId, Guid InTransitId);

    private sealed record TransactionRow(
        Guid Id,
        TransactionType Type,
        decimal Amount,
        string Currency,
        string? Description,
        Guid InitiatedBy,
        Guid? FollowUpOf,
        DateTimeOffset PostedAt);

    private sealed record EntryRow(Guid AccountId, decimal Amount, decimal? BalanceAfter)
    {
        public LedgerEntry ToEntry(Currency currency) => new(
            AccountId,
            Money.Of(Amount, currency),
            BalanceAfter is { } balance ? Money.Of(balance, currency) : null);
    }
}
