namespace DomainLayer.ValueObjects;

public readonly record struct TeacherDisciplineAssignRequest(
    int TeacherId,
    int DisciplineId,
    TeacherDisciplineRoleType Role);

