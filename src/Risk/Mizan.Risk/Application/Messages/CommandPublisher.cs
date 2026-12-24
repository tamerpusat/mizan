using Mizan.Risk.Domain.Cases;
using Mizan.SharedKernel;
using Mizan.UseCases.Messaging;

namespace Mizan.Risk.Application.Messages;

/// <summary>Turns what has happened to a case into what the ledger has to do.</summary>
internal sealed class CommandPublisher(IMessageSender messages)
{
    /// <summary>Belongs to saving the case: the messages are sent if the transaction is committed.</summary>
    public void Publish(RiskCase changed)
    {
        foreach (var domainEvent in changed.DequeueDomainEvents())
        {
            messages.Send(Translate(domainEvent), new MessageContext(domainEvent.EventId, domainEvent.OccurredAt));
        }
    }

    private static object Translate(IDomainEvent domainEvent) => domainEvent switch
    {
        WalletBlocked blocked => new FreezeWallet(blocked.WalletId, blocked.CaseId),
        WalletCleared cleared => new UnfreezeWallet(cleared.WalletId, cleared.CaseId),
        _ => throw new NotSupportedException($"There is no message that tells others about {domainEvent.GetType().Name}."),
    };
}
