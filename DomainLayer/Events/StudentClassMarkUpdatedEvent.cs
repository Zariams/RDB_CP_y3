using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public record StudentClassMarkUpdatedEvent(StudentClassMark Mark, DateTime OccurredOn) : IDomainEvent;

