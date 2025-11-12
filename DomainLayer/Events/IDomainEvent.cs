using System;

namespace DomainLayer.Events;

public interface IDomainEvent
{
    DateTime OccurredOn { get; }
}

