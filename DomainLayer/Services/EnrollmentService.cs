using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Entities;
using DomainLayer.Events;
using DomainLayer.Exceptions;
using DomainLayer.Interfaces.Repositories;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;

namespace DomainLayer.Services;

public class EnrollmentService : IEnrollmentService
{
    private readonly IStudentRepository _studentRepository;
    private readonly IUniversityOrganizationRepository _organizationRepository;
    private readonly IDomainEventDispatcher _eventDispatcher;

    public EnrollmentService(
        IStudentRepository studentRepository,
        IUniversityOrganizationRepository organizationRepository,
        IDomainEventDispatcher eventDispatcher)
    {
        _studentRepository = studentRepository;
        _organizationRepository = organizationRepository;
        _eventDispatcher = eventDispatcher;
    }

    public async Task<Student> EnrollStudentAsync(StudentEnrollmentRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        ValidateName(request.FirstName, nameof(request.FirstName));
        ValidateName(request.LastName, nameof(request.LastName));
        ValidateEnrollYear(request.EnrollYear);

        var group = await EnsureGroupExistsAsync(request.GroupId, cancellationToken);
        UniversityOrganization? speciality = null;

        if (request.SpecialityId.HasValue)
        {
            speciality = await EnsureSpecialityExistsAsync(request.SpecialityId.Value, cancellationToken);
        }

        await EnsureTicketIsUniqueAsync(request.StudentTicketNumber, cancellationToken);
        await EnsureStudentNameCombinationIsUniqueAsync(
            request.GroupId,
            request.EnrollYear,
            request.LastName,
            request.FirstName,
            request.MiddleName,
            cancellationToken);

        var student = new Student
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            MiddleName = NormalizeOptional(request.MiddleName),
            PhoneNumber = NormalizeOptional(request.PhoneNumber),
            Email = NormalizeOptional(request.Email),
            GroupId = group.Id,
            StudentTicketNumber = NormalizeOptional(request.StudentTicketNumber),
            EnrollYear = request.EnrollYear,
            SpecialityId = speciality?.Id,
            Gender = request.Gender
        };

        await _studentRepository.AddAsync(student, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new StudentEnrolledEvent(student.Id, student.GroupId, DateTime.UtcNow),
            cancellationToken);

        return student;
    }

    public async Task<Student> UpdateStudentAsync(StudentUpdateRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        ValidateName(request.FirstName, nameof(request.FirstName));
        ValidateName(request.LastName, nameof(request.LastName));
        ValidateEnrollYear(request.EnrollYear);

        var student = await _studentRepository.GetByIdAsync(request.StudentId, cancellationToken)
                      ?? throw new NotFoundException($"Student {request.StudentId} was not found.");

        var group = await EnsureGroupExistsAsync(request.GroupId, cancellationToken);
        UniversityOrganization? speciality = null;

        if (request.SpecialityId.HasValue)
        {
            speciality = await EnsureSpecialityExistsAsync(request.SpecialityId.Value, cancellationToken);
        }

        var normalizedTicket = NormalizeOptional(request.StudentTicketNumber);

        if (!string.Equals(student.StudentTicketNumber, normalizedTicket, StringComparison.Ordinal))
        {
            await EnsureTicketIsUniqueAsync(normalizedTicket, cancellationToken, request.StudentId);
        }

        student.FirstName = request.FirstName.Trim();
        student.LastName = request.LastName.Trim();
        student.MiddleName = NormalizeOptional(request.MiddleName);
        student.PhoneNumber = NormalizeOptional(request.PhoneNumber);
        student.Email = NormalizeOptional(request.Email);
        student.GroupId = group.Id;
        student.StudentTicketNumber = normalizedTicket;
        student.EnrollYear = request.EnrollYear;
        student.SpecialityId = speciality?.Id;
        student.Gender = request.Gender;

        await _studentRepository.UpdateAsync(student, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new StudentUpdatedEvent(student.Id, DateTime.UtcNow),
            cancellationToken);

        return student;
    }

    public async Task<Student> TransferStudentAsync(StudentTransferRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var student = await _studentRepository.GetByIdAsync(request.StudentId, cancellationToken)
                      ?? throw new NotFoundException($"Student {request.StudentId} was not found.");

        var fromGroupId = student.GroupId;

        var targetGroup = await EnsureGroupExistsAsync(request.TargetGroupId, cancellationToken);
        UniversityOrganization? speciality = null;

        if (request.TargetSpecialityId.HasValue)
        {
            speciality = await EnsureSpecialityExistsAsync(request.TargetSpecialityId.Value, cancellationToken);
        }

        student.GroupId = targetGroup.Id;
        student.SpecialityId = speciality?.Id;

        await _studentRepository.UpdateAsync(student, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new StudentTransferredEvent(student.Id, fromGroupId, student.GroupId, DateTime.UtcNow),
            cancellationToken);

        return student;
    }

    public Task<Student?> GetStudentAsync(int studentId, CancellationToken cancellationToken = default) =>
        _studentRepository.GetByIdAsync(studentId, cancellationToken);

    public async Task ExpelStudentAsync(StudentExpulsionRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var student = await _studentRepository.GetByIdAsync(request.StudentId, cancellationToken)
                      ?? throw new NotFoundException($"Student {request.StudentId} was not found.");

        var groupId = student.GroupId;
        var reason = NormalizeOptional(request.Reason);

        await _studentRepository.RemoveAsync(student, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new StudentExpelledEvent(student.Id, groupId, reason, DateTime.UtcNow),
            cancellationToken);
    }

    private async Task EnsureTicketIsUniqueAsync(string? ticketNumber, CancellationToken cancellationToken, int? excludingId = null)
    {
        if (string.IsNullOrWhiteSpace(ticketNumber))
        {
            return;
        }

        var existing = await _studentRepository.ListAsync(
            student => student.StudentTicketNumber == ticketNumber
                       && (!excludingId.HasValue || student.Id != excludingId.Value),
            cancellationToken);

        if (existing.Count > 0)
        {
            throw new DomainException("A student with the same ticket number already exists.");
        }
    }

    private async Task EnsureStudentNameCombinationIsUniqueAsync(
        int groupId,
        int enrollYear,
        string lastName,
        string firstName,
        string? middleName,
        CancellationToken cancellationToken)
    {
        var normalizedLast = lastName.Trim();
        var normalizedFirst = firstName.Trim();
        var normalizedMiddle = NormalizeOptional(middleName);

        var matches = await _studentRepository.ListAsync(
            student =>
                student.GroupId == groupId
                && student.EnrollYear == enrollYear
                && student.LastName == normalizedLast
                && student.FirstName == normalizedFirst
                && student.MiddleName == normalizedMiddle,
            cancellationToken);

        if (matches.Count > 0)
        {
            throw new DomainException("A student with the same name, group, and enrolment year already exists.");
        }
    }

    private async Task<UniversityOrganization> EnsureGroupExistsAsync(int groupId, CancellationToken cancellationToken)
    {
        var organization = await _organizationRepository.GetByIdAsync(groupId, cancellationToken)
                           ?? throw new NotFoundException($"Organization {groupId} was not found.");

        if (organization.Type != UniversityOrganizationType.Group)
        {
            throw new DomainException($"Organization {groupId} is not a group.");
        }

        return organization;
    }

    private async Task<UniversityOrganization> EnsureSpecialityExistsAsync(int specialityId, CancellationToken cancellationToken)
    {
        var organization = await _organizationRepository.GetByIdAsync(specialityId, cancellationToken)
                           ?? throw new NotFoundException($"Organization {specialityId} was not found.");

        if (organization.Type != UniversityOrganizationType.Speciality)
        {
            throw new DomainException($"Organization {specialityId} is not a speciality.");
        }

        return organization;
    }

    private static void ValidateName(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{parameterName} must be provided.");
        }
    }

    private static void ValidateEnrollYear(int enrollYear)
    {
        if (enrollYear < 1900 || enrollYear > DateTime.UtcNow.Year + 1)
        {
            throw new DomainException("Enroll year is out of the acceptable range.");
        }
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}


