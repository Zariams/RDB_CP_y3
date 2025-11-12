namespace DomainLayer.ValueObjects;

public readonly record struct ClassResourceUpdateRequest(
    ResourceType ResourceType,
    string DisplayName,
    int? TopicId,
    int? ClassId,
    string? FilePath,
    string? Url,
    long? FileSize,
    string? ContentType,
    int? UploadedByTeacherId);


