using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public record TeacherAssignedToDisciplineEvent(TeacherDisciplineRole Assignment, DateTime OccurredOn) : IDomainEvent;

