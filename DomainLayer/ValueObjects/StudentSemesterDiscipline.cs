namespace DomainLayer.ValueObjects;

public readonly record struct StudentSemesterDiscipline(
    int CurriculumPlanId,
    string SemesterName,
    int DisciplineId,
    string DisciplineName,
    DisciplineControlType ControlType,
    int? PlannedHours);


