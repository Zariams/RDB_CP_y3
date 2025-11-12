namespace DomainLayer.ValueObjects;

public readonly record struct TeacherCreateRequest(
    string FirstName,
    string MiddleName,
    string LastName,
    string Phone,
    string Email);

