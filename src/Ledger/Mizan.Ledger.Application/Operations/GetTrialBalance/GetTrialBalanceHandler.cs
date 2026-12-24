using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Ledger.Application.Operations.GetTrialBalance;

internal sealed class GetTrialBalanceHandler(IOperationsQueries operations, TimeProvider clock)
    : IQueryHandler<GetTrialBalanceQuery, TrialBalance>
{
    public async Task<Result<TrialBalance>> Handle(GetTrialBalanceQuery query, CancellationToken cancellationToken) =>
        new TrialBalance(await operations.GetTrialBalanceAsync(cancellationToken), clock.GetUtcNow());
}
