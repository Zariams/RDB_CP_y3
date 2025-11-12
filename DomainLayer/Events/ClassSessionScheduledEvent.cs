using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public sealed record ClassSessionScheduledEvent(
    ClassSession ClassSession,
    DateTime OccurredOn) : IDomainEvent;


