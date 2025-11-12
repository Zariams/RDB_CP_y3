using System;
using DomainLayer.ValueObjects;

namespace DomainLayer.Events;

public enum OrganizationChangeKind
{
    Created,
    Updated,
    Deleted
}

public sealed record OrganizationStructureChangedEvent(
    int OrganizationId,
    OrganizationChangeKind ChangeKind,
    UniversityOrganizationType OrganizationType,
    int? ParentId,
    DateTime OccurredOn) : IDomainEvent;



