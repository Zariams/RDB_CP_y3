using DomainLayer.ValueObjects;

namespace DomainLayer.ValueObjects;

public sealed record StudentEnrollmentRequest(
    string FirstName,
    string LastName,
    string? MiddleName,
    string? PhoneNumber,
    string? Email,
    int GroupId,
    string? StudentTicketNumber,
    int EnrollYear,
    int? SpecialityId,
    Gender? Gender);

public sealed record StudentUpdateRequest(
    int StudentId,
    string FirstName,
    string LastName,
    string? MiddleName,
    string? PhoneNumber,
    string? Email,
    int GroupId,
    string? StudentTicketNumber,
    int EnrollYear,
    int? SpecialityId,
    Gender? Gender);

public sealed record StudentTransferRequest(
    int StudentId,
    int TargetGroupId,
    int? TargetSpecialityId);

public sealed record StudentExpulsionRequest(
    int StudentId,
    string? Reason);


