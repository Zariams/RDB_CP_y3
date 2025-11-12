using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public record TeacherUpdatedEvent(Teacher Teacher, DateTime OccurredOn) : IDomainEvent;

