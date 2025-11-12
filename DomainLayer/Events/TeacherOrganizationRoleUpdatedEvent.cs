using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public record TeacherOrganizationRoleUpdatedEvent(TeacherOccupation Occupation, DateTime OccurredOn) : IDomainEvent;

