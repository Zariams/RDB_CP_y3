namespace DomainLayer.ValueObjects;

public sealed record AdminSubmissionEntry(
    int Id,
    int StudentId,
    string StudentName,
    int ClassId,
    string ClassName,
    string DisciplineName,
    string SubmissionType,
    DateTime SubmittedAt,
    bool IsGraded,
    byte? MarkHundred,
    string? MarkNational);

public sealed record AdminSubmissionDetail(
    int Id,
    int StudentId,
    string StudentName,
    int ClassId,
    string ClassName,
    string DisciplineName,
    string SubmissionType,
    string? TextAnswer,
    IReadOnlyList<AdminSubmissionAttachment> Attachments,
    DateTime SubmittedAt,
    bool IsGraded,
    byte? MarkHundred,
    string? MarkNational);

public sealed record AdminSubmissionAttachment(
    int Id,
    string FileName,
    string FilePath,
    string? ContentType,
    long FileSize,
    DateTime UploadedAt);


