using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public sealed record TopicUpdatedEvent(
    Topic Topic,
    DateTime OccurredOn) : IDomainEvent;


