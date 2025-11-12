namespace DomainLayer.ValueObjects;

public sealed record StudentDirectoryEntry(
    int StudentId,
    string LastName,
    string FirstName,
    string? MiddleName,
    string GroupName,
    string? SpecialityName,
    int EnrollYear,
    double? AverageScore,
    byte? ScoreCount);

public sealed record StudentDirectoryProfile(
    int StudentId,
    string LastName,
    string FirstName,
    string? MiddleName,
    string GroupName,
    string? SpecialityName,
    string? PhoneNumber,
    string? Email,
    int EnrollYear,
    double? AverageScore,
    byte? ScoreCount);
