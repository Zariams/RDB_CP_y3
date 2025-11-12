using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public record StudentDisciplineMarkRecordedEvent(StudentDisciplineMark Mark, DateTime OccurredOn) : IDomainEvent;

