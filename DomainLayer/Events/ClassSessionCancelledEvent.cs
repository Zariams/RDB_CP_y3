using System;

namespace DomainLayer.Events;

public sealed record ClassSessionCancelledEvent(
    int ClassSessionId,
    int TopicId,
    int DisciplineId,
    DateTime OccurredOn) : IDomainEvent;


