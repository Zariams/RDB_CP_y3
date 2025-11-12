using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public sealed record CurriculumPlanNodeCreatedEvent(
    CurriculumPlan Node,
    DateTime OccurredOn) : IDomainEvent;


