using System;

namespace DomainLayer.Events;

public sealed record StudentRatingGeneratedEvent(
    string ContextType,
    int ContextId,
    DateTime GeneratedAtUtc) : IDomainEvent
{
    public DateTime OccurredOn => GeneratedAtUtc;
}


