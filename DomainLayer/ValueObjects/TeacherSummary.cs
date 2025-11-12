namespace DomainLayer.ValueObjects;

public readonly record struct TeacherSummary(
    int Id,
    string FullName,
    string Email,
    string Phone);

