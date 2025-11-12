using System;

namespace DomainLayer.Events;

public sealed record ClassResourceRemovedEvent(
    int ResourceId,
    int? ClassId,
    int? TopicId,
    int DisciplineId,
    DateTime OccurredOn) : IDomainEvent;


