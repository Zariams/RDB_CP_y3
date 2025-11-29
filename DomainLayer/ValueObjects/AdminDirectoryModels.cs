namespace DomainLayer.ValueObjects;

public sealed record AdminStudentEntry(
    int Id,
    string FirstName,
    string LastName,
    string? MiddleName,
    string? PhoneNumber,
    string? Email,
    string? StudentTicketNumber,
    int GroupId,
    string? GroupName,
    int? SpecialityId,
    string? SpecialityName,
    int EnrollYear,
    string? Gender,
    double? AverageScore,
    byte? ScoreCount);

public sealed record AdminStudentDetail(
    int Id,
    string FirstName,
    string LastName,
    string? MiddleName,
    string? PhoneNumber,
    string? Email,
    string? StudentTicketNumber,
    int GroupId,
    string? GroupName,
    int? SpecialityId,
    string? SpecialityName,
    int EnrollYear,
    string? Gender,
    double? AverageScore,
    byte? ScoreCount);

public sealed record AdminTeacherEntry(
    int Id,
    string FirstName,
    string? MiddleName,
    string LastName,
    string? Phone,
    string? Email);

public sealed record AdminTeacherDetail(
    int Id,
    string FirstName,
    string? MiddleName,
    string LastName,
    string? Phone,
    string? Email);

public sealed record AdminTeacherDisciplineRole(
    int DisciplineId,
    string DisciplineName,
    string Role);

