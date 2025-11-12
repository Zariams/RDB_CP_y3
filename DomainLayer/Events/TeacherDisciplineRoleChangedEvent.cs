using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public record TeacherDisciplineRoleChangedEvent(TeacherDisciplineRole Assignment, DateTime OccurredOn) : IDomainEvent;

