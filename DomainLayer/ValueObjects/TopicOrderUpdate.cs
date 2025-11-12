namespace DomainLayer.ValueObjects;

public readonly record struct TopicOrderUpdate(
    int TopicId,
    byte OrderNumber);


