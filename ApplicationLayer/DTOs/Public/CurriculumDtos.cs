namespace ApplicationLayer.DTOs.Public;

public sealed class CurriculumNodeDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public int? ParentId { get; init; }
    public int? DisciplineId { get; init; }
    public int? SpecialityId { get; init; }
    public int? EnrollYear { get; init; }
    public int? PlannedHours { get; init; }
}

public sealed class SemesterDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
}


