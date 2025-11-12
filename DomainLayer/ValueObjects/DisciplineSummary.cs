namespace DomainLayer.ValueObjects;

public readonly record struct DisciplineSummary(
    int Id,
    string Name,
    DisciplineControlType ControlType);


