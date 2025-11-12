namespace DomainLayer.ValueObjects;

public readonly record struct ClassResourceCreateRequest(
    int DisciplineId,
    ResourceType ResourceType,
    string DisplayName,
    int? TopicId,
    int? ClassId,
    string? FilePath,
    string? Url,
    long? FileSize,
    string? ContentType,
    int? UploadedByTeacherId);


