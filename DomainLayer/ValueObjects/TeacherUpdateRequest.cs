namespace DomainLayer.ValueObjects;

public readonly record struct TeacherUpdateRequest(
    string FirstName,
    string MiddleName,
    string LastName,
    string Phone,
    string Email);

