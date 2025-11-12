namespace DomainLayer.ValueObjects;

public readonly record struct DisciplineTeacherQuery(
    int DisciplineId,
    bool IncludeCurriculumNeighbours = false,
    string? SearchTerm = null);

