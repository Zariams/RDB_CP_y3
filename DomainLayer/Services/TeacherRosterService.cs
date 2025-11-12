using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Entities;
using DomainLayer.Events;
using DomainLayer.Exceptions;
using DomainLayer.Interfaces.Repositories;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;

namespace DomainLayer.Services;

public class TeacherRosterService : ITeacherRosterService
{
    private readonly ITeacherRepository _teacherRepository;
    private readonly ITeacherDisciplineRoleRepository _teacherDisciplineRoleRepository;
    private readonly ITeacherOccupationRepository _teacherOccupationRepository;
    private readonly IStudentClassMarkRepository _studentClassMarkRepository;
    private readonly IStudentDisciplineMarkRepository _studentDisciplineMarkRepository;
    private readonly IDomainEventDispatcher _eventDispatcher;

    public TeacherRosterService(
        ITeacherRepository teacherRepository,
        ITeacherDisciplineRoleRepository teacherDisciplineRoleRepository,
        ITeacherOccupationRepository teacherOccupationRepository,
        IStudentClassMarkRepository studentClassMarkRepository,
        IStudentDisciplineMarkRepository studentDisciplineMarkRepository,
        IDomainEventDispatcher eventDispatcher)
    {
        _teacherRepository = teacherRepository;
        _teacherDisciplineRoleRepository = teacherDisciplineRoleRepository;
        _teacherOccupationRepository = teacherOccupationRepository;
        _studentClassMarkRepository = studentClassMarkRepository;
        _studentDisciplineMarkRepository = studentDisciplineMarkRepository;
        _eventDispatcher = eventDispatcher;
    }

    public async Task<Teacher> CreateTeacherAsync(TeacherCreateRequest request, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeRequest(request.FirstName, request.MiddleName, request.LastName, request.Phone, request.Email);

        await EnsureContactsAreUniqueAsync(normalized.Email, normalized.Phone, null, cancellationToken);
        await EnsureNoDuplicateIdentityAsync(normalized.FirstName, normalized.MiddleName, normalized.LastName, normalized.Email, null, cancellationToken);

        var teacher = new Teacher
        {
            FirstName = normalized.FirstName,
            MiddleName = normalized.MiddleName,
            LastName = normalized.LastName,
            Phone = normalized.Phone,
            Email = normalized.Email
        };

        await _teacherRepository.AddAsync(teacher, cancellationToken);

        await _eventDispatcher.DispatchAsync(new TeacherCreatedEvent(teacher, DateTime.UtcNow), cancellationToken);

        return teacher;
    }

    public async Task<Teacher> UpdateTeacherAsync(int teacherId, TeacherUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var teacher = await _teacherRepository.GetByIdAsync(teacherId, cancellationToken)
                      ?? throw new NotFoundException($"Teacher {teacherId} was not found.");

        var normalized = NormalizeRequest(request.FirstName, request.MiddleName, request.LastName, request.Phone, request.Email);

        await EnsureContactsAreUniqueAsync(normalized.Email, normalized.Phone, teacherId, cancellationToken);
        await EnsureNoDuplicateIdentityAsync(normalized.FirstName, normalized.MiddleName, normalized.LastName, normalized.Email, teacherId, cancellationToken);

        teacher.FirstName = normalized.FirstName;
        teacher.MiddleName = normalized.MiddleName;
        teacher.LastName = normalized.LastName;
        teacher.Phone = normalized.Phone;
        teacher.Email = normalized.Email;

        await _teacherRepository.UpdateAsync(teacher, cancellationToken);

        await _eventDispatcher.DispatchAsync(new TeacherUpdatedEvent(teacher, DateTime.UtcNow), cancellationToken);

        return teacher;
    }

    public async Task RemoveTeacherAsync(int teacherId, CancellationToken cancellationToken = default)
    {
        var teacher = await _teacherRepository.GetByIdAsync(teacherId, cancellationToken)
                      ?? throw new NotFoundException($"Teacher {teacherId} was not found.");

        EnsureNoAssignments(teacherId);
        EnsureNoMarks(teacherId);

        await _teacherRepository.RemoveAsync(teacher, cancellationToken);

        await _eventDispatcher.DispatchAsync(new TeacherRemovedEvent(teacher, DateTime.UtcNow), cancellationToken);
    }

    public async Task<Teacher> GetTeacherAsync(int teacherId, CancellationToken cancellationToken = default)
    {
        return await _teacherRepository.GetByIdAsync(teacherId, cancellationToken)
               ?? throw new NotFoundException($"Teacher {teacherId} was not found.");
    }

    public Task<IReadOnlyList<TeacherSummary>> ListTeachersAsync(CancellationToken cancellationToken = default)
    {
        var summaries = _teacherRepository.Query()
            .OrderBy(t => t.LastName)
            .ThenBy(t => t.FirstName)
            .ThenBy(t => t.MiddleName)
            .Select(t => new TeacherSummary(
                t.Id,
                ComposeFullName(t.FirstName, t.MiddleName, t.LastName),
                t.Email,
                t.Phone))
            .ToList();

        return Task.FromResult<IReadOnlyList<TeacherSummary>>(summaries);
    }

    public Task<IReadOnlyList<TeacherSummary>> SearchTeachersAsync(string searchTerm, int limit = 20, CancellationToken cancellationToken = default)
    {
        var boundedLimit = Math.Clamp(limit, 1, 100);
        var trimmedTerm = searchTerm?.Trim() ?? string.Empty;

        var query = _teacherRepository.Query();

        if (!string.IsNullOrWhiteSpace(trimmedTerm))
        {
            var lowered = trimmedTerm.ToLowerInvariant();

            query = query.Where(t =>
                t.FirstName.ToLower().Contains(lowered) ||
                t.MiddleName.ToLower().Contains(lowered) ||
                t.LastName.ToLower().Contains(lowered) ||
                t.Email.ToLower().Contains(lowered) ||
                t.Phone.ToLower().Contains(lowered));
        }

        var results = query
            .OrderBy(t => t.LastName)
            .ThenBy(t => t.FirstName)
            .ThenBy(t => t.MiddleName)
            .Take(boundedLimit)
            .Select(t => new TeacherSummary(
                t.Id,
                ComposeFullName(t.FirstName, t.MiddleName, t.LastName),
                t.Email,
                t.Phone))
            .ToList();

        return Task.FromResult<IReadOnlyList<TeacherSummary>>(results);
    }

    private void EnsureNoAssignments(int teacherId)
    {
        if (_teacherDisciplineRoleRepository.Query(role => role.TeacherId == teacherId).Any())
        {
            throw new DomainException("Cannot remove teacher while discipline assignments exist. Detach roles first.");
        }

        if (_teacherOccupationRepository.Query(occupation => occupation.TeacherId == teacherId).Any())
        {
            throw new DomainException("Cannot remove teacher while organization assignments exist. Close occupations first.");
        }
    }

    private void EnsureNoMarks(int teacherId)
    {
        if (_studentClassMarkRepository.Query(mark => mark.TeacherId == teacherId).Any())
        {
            throw new DomainException("Cannot remove teacher who still has class marks recorded. Reassign or remove marks first.");
        }

        if (_studentDisciplineMarkRepository.Query(mark => mark.TeacherId == teacherId).Any())
        {
            throw new DomainException("Cannot remove teacher who still has discipline marks recorded. Reassign or remove marks first.");
        }
    }

    private async Task EnsureContactsAreUniqueAsync(string email, string phone, int? teacherId, CancellationToken cancellationToken)
    {
        var emailConflict = _teacherRepository.Query(t => t.Email.ToLower() == email.ToLower());
        if (teacherId.HasValue)
        {
            emailConflict = emailConflict.Where(t => t.Id != teacherId.Value);
        }

        if (emailConflict.Any())
        {
            throw new DomainException($"Email '{email}' is already in use by another teacher.");
        }

        var phoneConflict = _teacherRepository.Query(t => t.Phone == phone);
        if (teacherId.HasValue)
        {
            phoneConflict = phoneConflict.Where(t => t.Id != teacherId.Value);
        }

        if (phoneConflict.Any())
        {
            throw new DomainException($"Phone '{phone}' is already in use by another teacher.");
        }

        await Task.CompletedTask;
    }

    private async Task EnsureNoDuplicateIdentityAsync(string firstName, string middleName, string lastName, string email, int? teacherId, CancellationToken cancellationToken)
    {
        var duplicates = _teacherRepository.Query(t =>
            t.FirstName == firstName &&
            t.MiddleName == middleName &&
            t.LastName == lastName &&
            t.Email == email);

        if (teacherId.HasValue)
        {
            duplicates = duplicates.Where(t => t.Id != teacherId.Value);
        }

        if (duplicates.Any())
        {
            throw new DomainException("Teacher with the same full name and email already exists.");
        }

        await Task.CompletedTask;
    }

    private static NormalizedTeacherData NormalizeRequest(string firstName, string middleName, string lastName, string phone, string email)
    {
        var normalizedFirst = NormalizeName(firstName, nameof(firstName));
        var normalizedMiddle = NormalizeName(middleName, nameof(middleName));
        var normalizedLast = NormalizeName(lastName, nameof(lastName));
        var normalizedPhone = NormalizePhone(phone);
        var normalizedEmail = NormalizeEmail(email);

        return new NormalizedTeacherData(normalizedFirst, normalizedMiddle, normalizedLast, normalizedPhone, normalizedEmail);
    }

    private static string NormalizeName(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{fieldName} is required.");
        }

        var trimmed = value.Trim();
        if (trimmed.Length == 0)
        {
            throw new DomainException($"{fieldName} cannot be empty.");
        }

        if (trimmed.Length == 1)
        {
            return trimmed.ToUpperInvariant();
        }

        var lower = trimmed.ToLowerInvariant();
        return char.ToUpperInvariant(lower[0]) + lower[1..];
    }

    private static string NormalizePhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new DomainException("Phone is required.");
        }

        var trimmed = phone.Trim();
        var hasPlus = trimmed.StartsWith("+", StringComparison.Ordinal);
        var digits = new string(trimmed.Where(char.IsDigit).ToArray());

        if (digits.Length < 5)
        {
            throw new DomainException("Phone must contain at least five digits.");
        }

        return hasPlus ? "+" + digits : digits;
    }

    private static string NormalizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new DomainException("Email is required.");
        }

        var trimmed = email.Trim();

        try
        {
            var mailAddress = new MailAddress(trimmed);
            return mailAddress.Address.ToLowerInvariant();
        }
        catch (FormatException)
        {
            throw new DomainException("Email format is invalid.");
        }
    }

    private static string ComposeFullName(string firstName, string middleName, string lastName) =>
        string.Join(" ", new[] { lastName, firstName, middleName }.Where(part => !string.IsNullOrWhiteSpace(part)));

    private readonly record struct NormalizedTeacherData(
        string FirstName,
        string MiddleName,
        string LastName,
        string Phone,
        string Email);
}

