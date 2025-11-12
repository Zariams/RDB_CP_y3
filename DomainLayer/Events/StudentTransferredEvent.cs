using System;

namespace DomainLayer.Events;

public sealed record StudentTransferredEvent(
    int StudentId,
    int FromGroupId,
    int ToGroupId,
    DateTime OccurredOn) : IDomainEvent;


