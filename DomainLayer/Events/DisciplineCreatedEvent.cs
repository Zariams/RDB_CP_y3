using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public sealed record DisciplineCreatedEvent(
    Discipline Discipline,
    DateTime OccurredOn) : IDomainEvent;


