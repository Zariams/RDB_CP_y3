using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public sealed record TopicCreatedEvent(
    Topic Topic,
    DateTime OccurredOn) : IDomainEvent;


