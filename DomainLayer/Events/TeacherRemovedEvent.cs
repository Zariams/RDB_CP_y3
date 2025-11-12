using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public record TeacherRemovedEvent(Teacher Teacher, DateTime OccurredOn) : IDomainEvent;

