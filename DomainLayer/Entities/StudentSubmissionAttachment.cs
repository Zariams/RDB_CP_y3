using System;

namespace DomainLayer.Entities;

public class StudentSubmissionAttachment
{
    public int Id { get; set; }
    public int SubmissionId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public DateTime UploadedAt { get; set; }

    public StudentSubmission? Submission { get; set; }
}

