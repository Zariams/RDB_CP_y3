using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public record StudentDisciplineMarkUpdatedEvent(StudentDisciplineMark Mark, DateTime OccurredOn) : IDomainEvent;

