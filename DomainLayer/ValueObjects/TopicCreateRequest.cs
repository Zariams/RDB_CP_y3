namespace DomainLayer.ValueObjects;

public readonly record struct TopicCreateRequest(
    int DisciplineId,
    string Name,
    byte? DesiredOrderNumber);


