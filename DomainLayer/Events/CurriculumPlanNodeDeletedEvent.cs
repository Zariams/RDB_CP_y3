using System;

namespace DomainLayer.Events;

public sealed record CurriculumPlanNodeDeletedEvent(
    int NodeId,
    DateTime OccurredOn) : IDomainEvent;


