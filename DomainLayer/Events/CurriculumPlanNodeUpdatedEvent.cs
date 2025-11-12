using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public sealed record CurriculumPlanNodeUpdatedEvent(
    CurriculumPlan Node,
    DateTime OccurredOn) : IDomainEvent;


