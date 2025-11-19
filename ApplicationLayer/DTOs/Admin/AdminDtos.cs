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

// Operations
public sealed record RolloverCommand(int FromYear, int ToYear);
public sealed record RecalculateRatingsCommand(int? SpecialityId, int? EnrollYear);


