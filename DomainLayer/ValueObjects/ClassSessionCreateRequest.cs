namespace DomainLayer.ValueObjects;

public readonly record struct ClassSessionCreateRequest(
    int DisciplineId,
    int TopicId,
    string Name,
    ClassType ClassType,
    byte MaxMark);


