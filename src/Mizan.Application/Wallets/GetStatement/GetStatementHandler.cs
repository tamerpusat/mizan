using Mizan.Application.Abstractions.Messaging;
using Mizan.Application.Abstractions.Security;
using Mizan.Domain.Wallets;
using Mizan.SharedKernel;

namespace Mizan.Application.Wallets.GetStatement;

internal sealed class GetStatementHandler(IWalletQueries wallets, ICurrentUser currentUser)
    : IQueryHandler<GetStatementQuery, Statement>
{
    public async Task<Result<Statement>> Handle(GetStatementQuery query, CancellationToken cancellationToken)
    {
        if (!await wallets.IsOwnedByAsync(query.WalletId, currentUser.Id, cancellationToken))
        {
            return WalletErrors.NotFound;
        }

        // One row more than asked for tells whether there is another page, without a second query.
        var lines = await wallets.GetStatementAsync(query.WalletId, query.Before, query.Limit + 1, cancellationToken);

        return lines.Count > query.Limit
            ? new Statement([.. lines.Take(query.Limit)], lines[query.Limit - 1].EntryId)
            : new Statement(lines, NextCursor: null);
    }
}
