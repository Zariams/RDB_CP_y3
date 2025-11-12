using System;

namespace DomainLayer.Events;

public sealed record StudentUpdatedEvent(
    int StudentId,
    DateTime OccurredOn) : IDomainEvent;


