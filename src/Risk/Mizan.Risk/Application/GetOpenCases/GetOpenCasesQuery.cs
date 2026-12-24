using Mizan.UseCases;

namespace Mizan.Risk.Application.GetOpenCases;

internal sealed record GetOpenCasesQuery : IQuery<IReadOnlyList<CaseOverview>>;

/// <param name="Id">Identifies the case.</param>
/// <param name="WalletNumber">Which wallet is suspicious.</param>
/// <param name="OwnerName">Whose wallet it is.</param>
/// <param name="Currency">The currency of the amounts.</param>
/// <param name="Pattern">What makes it suspicious, for example "PassThrough".</param>
/// <param name="IsUrgent">Whether the wallet has been frozen until somebody decides.</param>
/// <param name="Received">How much money it has received, if that matters.</param>
/// <param name="Sent">How much money it has sent, if that matters.</param>
/// <param name="Count">How many senders or payments there were, if that matters.</param>
/// <param name="OpenedAt">Since when somebody has to decide.</param>
internal sealed record CaseOverview(
    Guid Id,
    string WalletNumber,
    string OwnerName,
    string Currency,
    string Pattern,
    bool IsUrgent,
    decimal? Received,
    decimal? Sent,
    int? Count,
    DateTimeOffset OpenedAt);
