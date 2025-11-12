namespace DomainLayer.ValueObjects;

public readonly record struct OrganizationTeacherQuery(
    int OrganizationId,
    bool IncludeDescendants = true,
    TeacherOccupationType? OccupationFilter = null);

