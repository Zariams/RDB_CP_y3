using System;
using DomainLayer.ValueObjects;

namespace DomainLayer.Entities;

public class ClassResource
{
    public int Id { get; set; }
    public int? ClassId { get; set; }
    public int? TopicId { get; set; }
    public ResourceType ResourceType { get; set; } = ResourceType.File;
    public string DisplayName { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    public string? Url { get; set; }
    public long? FileSize { get; set; }
    public string? ContentType { get; set; }
    public DateTime UploadedAt { get; set; }
    public int? UploadedByTeacherId { get; set; }

    public ClassSession? Class { get; set; }
    public Topic? Topic { get; set; }
    public Teacher? UploadedByTeacher { get; set; }
}
