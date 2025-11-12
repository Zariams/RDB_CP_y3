using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public record TeacherCreatedEvent(Teacher Teacher, DateTime OccurredOn) : IDomainEvent;

