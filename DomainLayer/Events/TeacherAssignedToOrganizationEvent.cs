using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public record TeacherAssignedToOrganizationEvent(TeacherOccupation Occupation, DateTime OccurredOn) : IDomainEvent;

