using Mizan.Application.Operations.GetRecentTransactions;
using Mizan.Application.Operations.GetTrialBalance;

namespace Mizan.Application.Operations;

public interface IOperationsQueries
{
    Task<IReadOnlyList<TrialBalanceLine>> GetTrialBalanceAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<TransactionOverview>> GetRecentTransactionsAsync(int limit, CancellationToken cancellationToken);

    Task<IReadOnlyList<TransactionOverview>> GetTransactionsOfWalletAsync(
        Guid walletId, int limit, CancellationToken cancellationToken);
}
