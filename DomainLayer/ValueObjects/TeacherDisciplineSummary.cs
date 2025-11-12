namespace DomainLayer.ValueObjects;

public readonly record struct TeacherDisciplineSummary(
    int TeacherId,
    string TeacherName,
    int DisciplineId,
    string DisciplineName,
    TeacherDisciplineRoleType Role);

