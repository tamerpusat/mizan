using Mizan.Ledger.Application.Operations.CompareWithBank;
using Mizan.Ledger.Application.Operations.GetRecentTransactions;
using Mizan.Ledger.Application.Operations.GetTrialBalance;

namespace Mizan.Ledger.Application.Operations;

public interface IOperationsQueries
{
    Task<IReadOnlyList<TrialBalanceLine>> GetTrialBalanceAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<BankAccountOverview>> GetBankAccountsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<DifferenceOverview>> GetBankDifferencesAsync(int limit, CancellationToken cancellationToken);

    Task<IReadOnlyList<TransactionOverview>> GetRecentTransactionsAsync(int limit, CancellationToken cancellationToken);

    Task<IReadOnlyList<TransactionOverview>> GetTransactionsOfWalletAsync(
        Guid walletId, int limit, CancellationToken cancellationToken);
}
