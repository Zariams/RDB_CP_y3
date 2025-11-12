using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public sealed record ClassSessionUpdatedEvent(
    ClassSession ClassSession,
    DateTime OccurredOn) : IDomainEvent;


