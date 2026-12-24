using Mizan.Ledger.Application.Operations.GetRecentTransactions;
using Mizan.Ledger.Application.Operations.GetTrialBalance;

namespace Mizan.Ledger.Application.Operations;

public interface IOperationsQueries
{
    Task<IReadOnlyList<TrialBalanceLine>> GetTrialBalanceAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<TransactionOverview>> GetRecentTransactionsAsync(int limit, CancellationToken cancellationToken);

    Task<IReadOnlyList<TransactionOverview>> GetTransactionsOfWalletAsync(
        Guid walletId, int limit, CancellationToken cancellationToken);
}
