using Mizan.UseCases.Messaging;

namespace Mizan.Risk.Application.Messages;

// What this service asks the ledger to do. The ledger says what it needs for that, in its contract.

/// <param name="WalletId">Which wallet nobody may use any more.</param>
/// <param name="CaseId">Why. Only the same case can undo it.</param>
[MessageName("ledger.commands.freeze-wallet.v1")]
internal sealed record FreezeWallet(Guid WalletId, Guid CaseId);

/// <param name="WalletId">Which wallet can be used again, unless it is frozen for another reason.</param>
/// <param name="CaseId">Which case has turned out to be none.</param>
[MessageName("ledger.commands.unfreeze-wallet.v1")]
internal sealed record UnfreezeWallet(Guid WalletId, Guid CaseId);
