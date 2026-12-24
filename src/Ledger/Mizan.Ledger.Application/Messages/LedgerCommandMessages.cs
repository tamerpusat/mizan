using Mizan.UseCases.Messaging;

namespace Mizan.Ledger.Application.Messages;

// What others can ask the ledger to do. Who may do so stands in the settings of the broker. As with the events, others
// depend on the names and on the fields.

/// <param name="WalletId">Which wallet nobody may use any more.</param>
/// <param name="CaseId">Which case of the risk service is the reason.</param>
[MessageName("ledger.commands.freeze-wallet.v1")]
public sealed record FreezeWalletMessage(Guid WalletId, Guid CaseId);

/// <param name="WalletId">Which wallet can be used again, unless it is frozen for another reason.</param>
/// <param name="CaseId">Which case of the risk service is no reason any more.</param>
[MessageName("ledger.commands.unfreeze-wallet.v1")]
public sealed record UnfreezeWalletMessage(Guid WalletId, Guid CaseId);
