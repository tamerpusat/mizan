namespace Mizan.Risk.Application.GetOpenCases;

internal interface ICaseQueries
{
    /// <returns>The urgent ones first, and of those the one that has been waiting longest.</returns>
    Task<IReadOnlyList<CaseOverview>> GetOpenAsync(int limit, CancellationToken cancellationToken);
}
