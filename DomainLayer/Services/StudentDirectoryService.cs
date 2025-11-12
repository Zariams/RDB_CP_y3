using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Entities;
using DomainLayer.Exceptions;
using DomainLayer.Interfaces.Repositories;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;

namespace DomainLayer.Services;

public class StudentDirectoryService : IStudentDirectoryService
{
    private readonly IStudentRepository _studentRepository;
    private readonly IUniversityOrganizationRepository _organizationRepository;

    public StudentDirectoryService(
        IStudentRepository studentRepository,
        IUniversityOrganizationRepository organizationRepository)
    {
        _studentRepository = studentRepository;
        _organizationRepository = organizationRepository;
    }

    public async Task<IReadOnlyList<StudentDirectoryEntry>> ListByOrganizationAsync(
        int organizationId,
        bool includeDescendants,
        CancellationToken cancellationToken = default)
    {
        var organization = await _organizationRepository.GetByIdAsync(organizationId, cancellationToken)
                           ?? throw new NotFoundException($"Organization {organizationId} was not found.");

        var scopeIds = includeDescendants
            ? await ResolveOrganizationScopeAsync(organizationId, cancellationToken)
            : new HashSet<int> { organizationId };

        var students = _studentRepository.Query()
            .Where(student =>
                scopeIds.Contains(student.GroupId)
                || (student.SpecialityId.HasValue && scopeIds.Contains(student.SpecialityId.Value)))
            .Select(student => new StudentDirectoryEntry(
                student.Id,
                student.LastName,
                student.FirstName,
                student.MiddleName,
                student.Group != null ? student.Group.Name : string.Empty,
                student.Speciality != null ? student.Speciality.Name : null,
                student.EnrollYear,
                student.AverageScore,
                student.ScoreCount))
            .OrderBy(entry => entry.LastName)
            .ThenBy(entry => entry.FirstName)
            .ThenBy(entry => entry.MiddleName)
            .ToList();

        return students;
    }

    public async Task<IReadOnlyList<StudentDirectoryEntry>> ListBySpecialityAsync(
        int specialityId,
        int enrollYear,
        CancellationToken cancellationToken = default)
    {
        var speciality = await _organizationRepository.GetByIdAsync(specialityId, cancellationToken)
                        ?? throw new NotFoundException($"Organization {specialityId} was not found.");

        var students = _studentRepository.Query()
            .Where(student =>
                student.SpecialityId == specialityId
                && student.EnrollYear == enrollYear)
            .Select(student => new StudentDirectoryEntry(
                student.Id,
                student.LastName,
                student.FirstName,
                student.MiddleName,
                student.Group != null ? student.Group.Name : string.Empty,
                student.Speciality != null ? student.Speciality.Name : speciality.Name,
                student.EnrollYear,
                student.AverageScore,
                student.ScoreCount))
            .OrderBy(entry => entry.LastName)
            .ThenBy(entry => entry.FirstName)
            .ThenBy(entry => entry.MiddleName)
            .ToList();

        return students;
    }

    public async Task<StudentDirectoryProfile?> GetStudentProfileAsync(
        int studentId,
        CancellationToken cancellationToken = default)
    {
        var profile = _studentRepository.Query()
            .Where(student => student.Id == studentId)
            .Select(student => new StudentDirectoryProfile(
                student.Id,
                student.LastName,
                student.FirstName,
                student.MiddleName,
                student.Group != null ? student.Group.Name : string.Empty,
                student.Speciality != null ? student.Speciality.Name : null,
                student.PhoneNumber,
                student.Email,
                student.EnrollYear,
                student.AverageScore,
                student.ScoreCount))
            .FirstOrDefault();

        return profile;
    }

    public Task<IReadOnlyList<StudentDirectoryEntry>> SearchAsync(
        string searchTerm,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return Task.FromResult<IReadOnlyList<StudentDirectoryEntry>>(Array.Empty<StudentDirectoryEntry>());
        }

        var normalized = searchTerm.Trim();
        var lowered = normalized.ToLowerInvariant();

        var results = _studentRepository.Query()
            .Where(student =>
                student.LastName.ToLower().Contains(lowered)
                || student.FirstName.ToLower().Contains(lowered)
                || (student.MiddleName != null && student.MiddleName.ToLower().Contains(lowered))
                || (student.Email != null && student.Email.ToLower().Contains(lowered))
                || (student.PhoneNumber != null && student.PhoneNumber.ToLower().Contains(lowered))
                || (student.StudentTicketNumber != null && student.StudentTicketNumber.ToLower().Contains(lowered))
                || (student.Group != null && student.Group.Name.ToLower().Contains(lowered))
                || (student.Speciality != null && student.Speciality.Name.ToLower().Contains(lowered)))
            .Select(student => new StudentDirectoryEntry(
                student.Id,
                student.LastName,
                student.FirstName,
                student.MiddleName,
                student.Group != null ? student.Group.Name : string.Empty,
                student.Speciality != null ? student.Speciality.Name : null,
                student.EnrollYear,
                student.AverageScore,
                student.ScoreCount))
            .OrderBy(entry => entry.LastName)
            .ThenBy(entry => entry.FirstName)
            .ThenBy(entry => entry.MiddleName)
            .ToList();

        return Task.FromResult<IReadOnlyList<StudentDirectoryEntry>>(results);
    }

    private async Task<HashSet<int>> ResolveOrganizationScopeAsync(int organizationId, CancellationToken cancellationToken)
    {
        var allOrganizations = await _organizationRepository.ListAsync(cancellationToken);

        var lookup = allOrganizations
            .GroupBy(org => org.ParentId)
            .ToDictionary(group => group.Key, group => group.Select(o => o.Id).ToList());

        var scope = new HashSet<int> { organizationId };
        var stack = new Stack<int>();
        stack.Push(organizationId);

        while (stack.Count > 0)
        {
            var current = stack.Pop();

            if (!lookup.TryGetValue(current, out var children))
            {
                continue;
            }

            foreach (var child in children)
            {
                if (scope.Add(child))
                {
                    stack.Push(child);
                }
            }
        }

        return scope;
    }
}


