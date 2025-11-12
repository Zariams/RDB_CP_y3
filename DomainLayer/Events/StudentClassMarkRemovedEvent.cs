using System;

namespace DomainLayer.Events;

public record StudentClassMarkRemovedEvent(int StudentId, int ClassId, byte TryNumber, DateTime OccurredOn) : IDomainEvent;

