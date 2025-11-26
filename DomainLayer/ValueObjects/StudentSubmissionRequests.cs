using System.Collections.Generic;

namespace DomainLayer.ValueObjects;

public sealed record StudentSubmissionCreateRequest(
    int StudentId,
    int ClassId,
    string? TextAnswer,
    IReadOnlyCollection<StudentSubmissionAttachmentRequest> Attachments);

public sealed record StudentSubmissionUpdateRequest(
    string? TextAnswer,
    IReadOnlyCollection<StudentSubmissionAttachmentRequest> Attachments);

public sealed record StudentSubmissionAttachmentRequest(
    string FileName,
    string FilePath,
    string ContentType,
    long FileSize);

public sealed record StudentSubmissionSummary(
    int SubmissionId,
    int StudentId,
    int ClassId,
    int DisciplineId,
    string DisciplineName,
    string ClassName,
    string StudentFullName,
    bool IsGraded,
    byte? Grade,
    string? GradeNational,
    string? TeacherName,
    string? TextAnswer,
    IReadOnlyCollection<StudentSubmissionAttachmentInfo> Attachments,
    System.DateTime SubmittedAtUtc);

public sealed record StudentSubmissionAttachmentInfo(
    int AttachmentId,
    string FileName,
    string FilePath,
    string ContentType,
    long FileSize);

public sealed record ClassAssignmentSummary(
    int ClassId,
    string ClassName,
    int DisciplineId,
    string DisciplineName,
    System.DateTime? ScheduledDate);

public sealed record ClassSubmissionProgress(
    int ClassId,
    string ClassName,
    int ExpectedStudents,
    int SubmittedCount,
    int GradedCount);

public sealed record SubmissionProgressSummary(
    string Scope,
    int ScopeId,
    int ExpectedStudents,
    int SubmittedCount,
    int GradedCount,
    IReadOnlyCollection<ClassSubmissionProgress> Classes);

public sealed record EnrolledStudentSummary(
    int StudentId,
    string StudentFullName);


