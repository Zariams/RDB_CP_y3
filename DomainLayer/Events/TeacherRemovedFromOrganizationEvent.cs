using System;
using DomainLayer.Entities;

namespace DomainLayer.Events;

public record TeacherRemovedFromOrganizationEvent(TeacherOccupation Occupation, DateTime OccurredOn) : IDomainEvent;

