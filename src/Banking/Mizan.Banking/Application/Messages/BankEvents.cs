using Mizan.UseCases.Messaging;

namespace Mizan.Banking.Application.Messages;

// What the bank reports on its own. It does so over HTTP, and from there on these are messages like all others: stored
// before they are answered, handled once however often they come, and tried again if something goes wrong.

[MessageName("bank.events.transfer-executed.v1")]
internal sealed record TransferExecuted(Guid Reference);

/// <param name="Reference">Which transfer it is about.</param>
/// <param name="Reason">Why, in one of the codes that banks have for this, such as "AC04". Not every bank says it.</param>
[MessageName("bank.events.transfer-rejected.v1")]
internal sealed record TransferRejected(Guid Reference, string? Reason = null);
