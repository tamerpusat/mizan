using Mizan.SharedKernel;
using Mizan.UseCases;

namespace Mizan.Risk.Application.GetOpenCases;

internal sealed class GetOpenCasesHandler(ICaseQueries cases) : IQueryHandler<GetOpenCasesQuery, IReadOnlyList<CaseOverview>>
{
    /// <summary>More than anybody can deal with at once. When some of them are decided, others take their place.</summary>
    private const int Limit = 50;

    public async Task<Result<IReadOnlyList<CaseOverview>>> Handle(
        GetOpenCasesQuery query, CancellationToken cancellationToken) =>
        Result.Success(await cases.GetOpenAsync(Limit, cancellationToken));
}
