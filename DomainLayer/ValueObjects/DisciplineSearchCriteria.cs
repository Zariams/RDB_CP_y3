namespace DomainLayer.ValueObjects;

public readonly record struct DisciplineSearchCriteria(
    string? NameContains,
    DisciplineControlType? ControlType);


