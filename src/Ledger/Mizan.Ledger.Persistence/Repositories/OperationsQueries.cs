using Mizan.Database;
using Mizan.Ledger.Application.Operations;
using Mizan.Ledger.Application.Operations.GetRecentTransactions;
using Mizan.Ledger.Application.Operations.GetTrialBalance;

namespace Mizan.Ledger.Persistence.Repositories;

internal sealed class OperationsQueries(DbSession session) : IOperationsQueries
{
    public Task<IReadOnlyList<TrialBalanceLine>> GetTrialBalanceAsync(CancellationToken cancellationToken) =>
        session.QueryAsync<TrialBalanceLine>(Sql.Operations.GetTrialBalance, parameters: null, cancellationToken);

    public Task<IReadOnlyList<TransactionOverview>> GetRecentTransactionsAsync(
        int limit, CancellationToken cancellationToken) =>
        session.QueryAsync<TransactionOverview>(
            Sql.Operations.GetRecentTransactions, new { Limit = limit }, cancellationToken);

    public Task<IReadOnlyList<TransactionOverview>> GetTransactionsOfWalletAsync(
        Guid walletId, int limit, CancellationToken cancellationToken) =>
        session.QueryAsync<TransactionOverview>(
            Sql.Operations.GetTransactionsOfWallet, new { WalletId = walletId, Limit = limit }, cancellationToken);
}
