namespace DomainLayer.ValueObjects;

public readonly record struct ClassSessionUpdateRequest(
    string Name,
    ClassType ClassType,
    byte MaxMark);


