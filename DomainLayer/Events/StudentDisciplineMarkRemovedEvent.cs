using System;

namespace DomainLayer.Events;

public record StudentDisciplineMarkRemovedEvent(int StudentId, int DisciplineId, byte TryNumber, DateTime OccurredOn) : IDomainEvent;

