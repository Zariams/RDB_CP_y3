namespace DomainLayer.ValueObjects;

public readonly record struct DisciplineCreateRequest(
    string Name,
    DisciplineControlType ControlType);


