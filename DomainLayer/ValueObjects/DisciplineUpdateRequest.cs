namespace DomainLayer.ValueObjects;

public readonly record struct DisciplineUpdateRequest(
    string Name,
    DisciplineControlType ControlType);


