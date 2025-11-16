using System.Collections.Generic;

namespace ApplicationLayer.DTOs.Public;

public sealed class OrganizationNodeDto
{
    public short Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public IReadOnlyList<OrganizationNodeDto> Children { get; init; } = new List<OrganizationNodeDto>();
}

public sealed class FacultyDto
{
    public short Id { get; init; }
    public string Name { get; init; } = string.Empty;
}

public sealed class DepartmentDto
{
    public short Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public short FacultyId { get; init; }
}

public sealed class SpecialityDto
{
    public short Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public short DepartmentId { get; init; }
}


