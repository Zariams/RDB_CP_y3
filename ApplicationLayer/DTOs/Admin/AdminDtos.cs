namespace ApplicationLayer.DTOs.Admin;

// Identity & User Management
public sealed record CreateUserCommand(string Email, string? UserName, string Password);
public sealed record AssignRoleCommand(string UserId, string RoleName);
public sealed record RemoveRoleCommand(string UserId, string RoleName);
public sealed record LinkTeacherCommand(int TeacherId, string UserId);
public sealed record LinkStudentCommand(int StudentId, string UserId);

// Organization
public sealed record CreateOrganizationUnitCommand(
    string Name,
    int? ParentId,
    string Type);
public sealed record UpdateOrganizationUnitCommand(
    int Id,
    string Name,
    int? ParentId);
public sealed record AssignTeacherOccupationCommand(
    int TeacherId,
    int OrganizationId,
    string OccupationType,
    DateTime? StartDate,
    DateTime? EndDate);
public sealed record UpdateTeacherOccupationCommand(
    int TeacherId,
    int OrganizationId,
    string OccupationType,
    DateTime? StartDate,
    DateTime? EndDate);

// Catalog (Discipline, Topic, Class, Resource)
public sealed record CreateDisciplineCommand(string Name, string ControlType);
public sealed record UpdateDisciplineCommand(int Id, string Name, string ControlType);
public sealed record CreateTopicCommand(int DisciplineId, string Name, byte OrderNumber);
public sealed record UpdateTopicCommand(int Id, string Name, byte OrderNumber);
public sealed record CreateClassCommand(
    int TopicId,
    string Name,
    string ClassType,
    byte MaxMark);
public sealed record UpdateClassCommand(
    int Id,
    string Name,
    string ClassType,
    byte MaxMark);
public sealed record AttachClassResourceCommand(
    int? ClassId,
    int? TopicId,
    string ResourceType,
    string DisplayName,
    string? FilePath,
    string? Url,
    long? FileSize,
    string? ContentType);
public sealed record UpdateClassResourceCommand(
    int Id,
    string DisplayName,
    string? FilePath,
    string? Url);

// Read DTOs for Catalog
public sealed class TopicDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public byte OrderNumber { get; init; }
}

public sealed class ClassDto
{
    public int Id { get; init; }
    public int TopicId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string ClassType { get; init; } = string.Empty;
    public byte MaxMark { get; init; }
}

public sealed class ClassResourceDto
{
    public int Id { get; init; }
    public int? ClassId { get; init; }
    public int? TopicId { get; init; }
    public string ResourceType { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string? FilePath { get; init; }
    public string? Url { get; init; }
}

// Curriculum
public sealed record CreateCurriculumPlanCommand(
    string Name,
    int? ParentId,
    string Type,
    int? SpecialityId,
    int? PlannedHours,
    int? DisciplineId,
    int? EnrollYear);
public sealed record UpdateCurriculumPlanCommand(
    int Id,
    string Name,
    int? ParentId,
    int? PlannedHours,
    int? DisciplineId);
public sealed record CreateCurriculumNodeCommand(
    string Name,
    int? ParentId,
    string Type,
    int? SpecialityId,
    int? PlannedHours,
    int? DisciplineId,
    int? EnrollYear);
public sealed record UpdateCurriculumNodeCommand(
    int Id,
    string Name,
    int? ParentId,
    int? PlannedHours,
    int? DisciplineId);

// Directory (Student, Teacher)
public sealed record CreateStudentCommand(
    string FirstName,
    string LastName,
    string? MiddleName,
    string? PhoneNumber,
    string? Email,
    int GroupId,
    string? StudentTicketNumber,
    int EnrollYear,
    int? SpecialityId,
    string? Gender);
public sealed record UpdateStudentCommand(
    int Id,
    string FirstName,
    string LastName,
    string? MiddleName,
    string? PhoneNumber,
    string? Email,
    int GroupId,
    string? StudentTicketNumber,
    int? SpecialityId,
    string? Gender);
public sealed record TransferStudentCommand(
    int StudentId,
    int NewGroupId,
    int? NewSpecialityId,
    DateTime TransferredAt);
public sealed record CreateTeacherCommand(
    string FirstName,
    string MiddleName,
    string LastName,
    string Phone,
    string Email);
public sealed record UpdateTeacherCommand(
    int Id,
    string FirstName,
    string MiddleName,
    string LastName,
    string Phone,
    string Email);

// Teacher Discipline Role
public sealed record AssignTeacherToDisciplineCommand(
    int TeacherId,
    int DisciplineId,
    string Role);
public sealed record UpdateTeacherDisciplineRoleCommand(
    int TeacherId,
    int DisciplineId,
    string Role);

// Marks
public sealed record AdminRecordClassMarkCommand(
    int StudentId,
    int ClassId,
    byte MarkHundred,
    byte TryNumber,
    DateTime EvaluationDate,
    int? TeacherId);
public sealed record AdminRecordDisciplineMarkCommand(
    int StudentId,
    int DisciplineId,
    byte MarkHundred,
    string MarkNational,
    byte TryNumber,
    DateTime EvaluationDate,
    int TeacherId);

// Submissions
public sealed record UpdateSubmissionMetadataCommand(
    int SubmissionId,
    string? Comment);

// Ratings
public sealed record RatingQuery(
    int? GroupId,
    int? SpecialityId,
    int? Course,
    int? FacultyId,
    bool CurrentSemesterOnly = true);
public sealed record StudentRatingDto(
    int StudentId,
    string StudentName,
    int? GroupId,
    string? GroupName,
    int? SpecialityId,
    string? SpecialityName,
    int? FacultyId,
    string? FacultyName,
    byte MarkHundred,
    string MarkNational,
    double? AverageScore);

// Export-specific DTO without AverageScore property
public sealed record StudentRatingExportDto(
    int StudentId,
    string StudentName,
    int? GroupId,
    string? GroupName,
    int? SpecialityId,
    string? SpecialityName,
    int? FacultyId,
    string? FacultyName,
    byte MarkHundred,
    string MarkNational);

// Operations
public sealed record RolloverCommand(int FromYear, int ToYear);
public sealed record RecalculateRatingsCommand(int? SpecialityId, int? EnrollYear);

// Read DTOs for Admin Services
public sealed record StudentDto(
    int Id,
    string FirstName,
    string LastName,
    string? MiddleName,
    string? PhoneNumber,
    string? Email,
    string? TicketNumber,
    int GroupId,
    string? GroupName,
    int? SpecialityId,
    string? SpecialityName,
    int EnrollYear,
    string? Gender,
    double? AverageScore,
    byte? ScoreCount);

public sealed record StudentDetailDto(
    int Id,
    string FirstName,
    string LastName,
    string? MiddleName,
    string? PhoneNumber,
    string? Email,
    string? TicketNumber,
    int GroupId,
    string? GroupName,
    int? SpecialityId,
    string? SpecialityName,
    int EnrollYear,
    string? Gender,
    double? AverageScore,
    byte? ScoreCount,
    string? LinkedUserId);

public sealed record StudentQuery(
    string? SearchTerm,
    int? GroupId,
    int? SpecialityId,
    int? EnrollYear,
    int Page = 1,
    int PageSize = 20);

public sealed record TeacherDto(
    int Id,
    string FirstName,
    string MiddleName,
    string LastName,
    string Phone,
    string Email,
    string? LinkedUserId);

public sealed record TeacherDetailDto(
    int Id,
    string FirstName,
    string MiddleName,
    string LastName,
    string Phone,
    string Email,
    string? LinkedUserId,
    IReadOnlyList<TeacherDisciplineRoleDto> DisciplineRoles);

public sealed record TeacherDisciplineRoleDto(
    int DisciplineId,
    string DisciplineName,
    string Role);

public sealed record TeacherQuery(
    string? SearchTerm,
    int Page = 1,
    int PageSize = 20);

public sealed record ClassMarkDto(
    int StudentId,
    string StudentName,
    int ClassId,
    string ClassName,
    string DisciplineName,
    byte MarkHundred,
    byte TryNumber,
    DateTime EvaluationDate,
    int? TeacherId,
    string? TeacherName,
    bool IsBestTry);

public sealed record DisciplineMarkDto(
    int StudentId,
    string StudentName,
    int DisciplineId,
    string DisciplineName,
    byte MarkHundred,
    string MarkNational,
    byte TryNumber,
    DateTime EvaluationDate,
    int TeacherId,
    string? TeacherName,
    bool IsBestTry);

public sealed record MarkLogEntryDto(
    int LogId,
    int StudentId,
    string StudentName,
    int? ClassId,
    string? ClassName,
    int? DisciplineId,
    string? DisciplineName,
    string OperationType,
    byte? OldMarkHundred,
    byte? NewMarkHundred,
    string? OldMarkNational,
    string? NewMarkNational,
    DateTime? OldEvaluationDate,
    DateTime? NewEvaluationDate,
    DateTime ModifiedTime,
    int? ModifierTeacherId,
    string? ModifierTeacherName);

public sealed record MarkQuery(
    int? StudentId,
    int? ClassId,
    int? DisciplineId,
    DateTime? FromDate,
    DateTime? ToDate,
    int Page = 1,
    int PageSize = 20);

public sealed record SubmissionDto(
    int Id,
    int StudentId,
    string StudentName,
    int ClassId,
    string ClassName,
    string DisciplineName,
    string SubmissionType,
    DateTime SubmittedAt,
    bool IsGraded,
    byte? Grade,
    string? GradeNational);

public sealed record SubmissionDetailDto(
    int Id,
    int StudentId,
    string StudentName,
    int ClassId,
    string ClassName,
    string DisciplineName,
    string SubmissionType,
    string? TextAnswer,
    IReadOnlyList<SubmissionAttachmentDto> Attachments,
    DateTime SubmittedAt,
    bool IsGraded,
    byte? Grade,
    string? GradeNational,
    string? Comment);

public sealed record SubmissionAttachmentDto(
    int Id,
    string FileName,
    string FilePath,
    string? ContentType,
    long FileSize,
    DateTime UploadedAt);

public sealed record SubmissionQuery(
    int? StudentId,
    int? ClassId,
    int? DisciplineId,
    string? SubmissionType,
    bool? IsGraded,
    DateTime? FromDate,
    DateTime? ToDate,
    int Page = 1,
    int PageSize = 20);

public sealed record UserDto(
    string Id,
    string Email,
    string? UserName,
    bool IsEnabled,
    IReadOnlyList<string> Roles,
    string? LinkedTeacherId,
    string? LinkedTeacherName,
    int? LinkedStudentId,
    string? LinkedStudentName);

public sealed record UserDetailDto(
    string Id,
    string Email,
    string? UserName,
    bool IsEnabled,
    IReadOnlyList<string> Roles,
    int? LinkedTeacherId,
    string? LinkedTeacherName,
    int? LinkedStudentId,
    string? LinkedStudentName,
    DateTime? LastLoginAt);

public sealed record UserQuery(
    string? SearchTerm,
    string? Role,
    bool? IsEnabled,
    int Page = 1,
    int PageSize = 20);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize);


