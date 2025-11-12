using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public record TeacherRemovedFromDisciplineEvent(TeacherDisciplineRole Assignment, DateTime OccurredOn) : IDomainEvent;

