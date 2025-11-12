using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public record StudentClassMarkRecordedEvent(StudentClassMark Mark, DateTime OccurredOn) : IDomainEvent;

