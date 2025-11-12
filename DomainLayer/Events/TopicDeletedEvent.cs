using System;

namespace DomainLayer.Events;

public sealed record TopicDeletedEvent(
    int TopicId,
    int DisciplineId,
    DateTime OccurredOn) : IDomainEvent;


