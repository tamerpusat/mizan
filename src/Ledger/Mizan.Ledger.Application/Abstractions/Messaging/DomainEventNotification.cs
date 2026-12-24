using MediatR;
using Mizan.SharedKernel;

namespace Mizan.Ledger.Application.Abstractions.Messaging;

/// <summary>Carries a domain event through MediatR, so that the domain does not need to know about MediatR.</summary>
public sealed record DomainEventNotification<TEvent>(TEvent DomainEvent) : INotification
    where TEvent : IDomainEvent;
