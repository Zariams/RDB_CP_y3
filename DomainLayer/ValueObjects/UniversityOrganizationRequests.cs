using System.Collections.Generic;

namespace DomainLayer.ValueObjects;

public sealed record UniversityOrganizationCreateRequest(
    string Name,
    UniversityOrganizationType Type,
    int? ParentId);

public sealed record UniversityOrganizationUpdateRequest(
    string Name,
    UniversityOrganizationType? Type,
    int? ParentId);

public sealed record UniversityOrganizationNode(
    int Id,
    string Name,
    UniversityOrganizationType Type,
    int? ParentId,
    IReadOnlyList<UniversityOrganizationNode> Children);



