using Mizan.Application.Abstractions.Messaging;
using Mizan.SharedKernel;

namespace Mizan.Application.Operations.GetTrialBalance;

internal sealed class GetTrialBalanceHandler(IOperationsQueries operations, TimeProvider clock)
    : IQueryHandler<GetTrialBalanceQuery, TrialBalance>
{
    public async Task<Result<TrialBalance>> Handle(GetTrialBalanceQuery query, CancellationToken cancellationToken) =>
        new TrialBalance(await operations.GetTrialBalanceAsync(cancellationToken), clock.GetUtcNow());
}
