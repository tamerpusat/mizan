using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Ledger.Application.Operations.CompareWithBank;

internal sealed class CompareWithBankHandler(IOperationsQueries operations)
    : IQueryHandler<CompareWithBankQuery, BankComparison>
{
    /// <summary>If there are more, something is wrong that nobody can put right line by line.</summary>
    private const int MostDifferences = 100;

    public async Task<Result<BankComparison>> Handle(CompareWithBankQuery query, CancellationToken cancellationToken)
    {
        var accounts = await operations.GetBankAccountsAsync(cancellationToken);
        var differences = await operations.GetBankDifferencesAsync(MostDifferences, cancellationToken);
        return new BankComparison(accounts.Min(account => account.KnownUntil), accounts, differences);
    }
}
