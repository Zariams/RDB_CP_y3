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
    private readonly ICurriculumPlanRepository _curriculumPlanRepository;

    public StudentDirectoryService(
        IStudentRepository studentRepository,
        IUniversityOrganizationRepository organizationRepository,
        ICurriculumPlanRepository curriculumPlanRepository)
    {
        _studentRepository = studentRepository;
        _organizationRepository = organizationRepository;
        _curriculumPlanRepository = curriculumPlanRepository;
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

        // Load all students using ListAsync (which uses raw SQL with AES_DECRYPT)
        var allStudents = await _studentRepository.ListAsync(cancellationToken);
        
        // Filter and project in memory
        var students = allStudents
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

        // Load all students using ListAsync (which uses raw SQL with AES_DECRYPT)
        var allStudents = await _studentRepository.ListAsync(cancellationToken);
        
        // Filter and project in memory
        var students = allStudents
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
        // Use GetByIdAsync which uses raw SQL with AES_DECRYPT
        var student = await _studentRepository.GetByIdAsync(studentId, cancellationToken);
        
        if (student == null)
        {
            return null;
        }

        var profile = new StudentDirectoryProfile(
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
            student.ScoreCount);

        return profile;
    }

    public async Task<IReadOnlyList<StudentDirectoryEntry>> SearchAsync(
        string searchTerm,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return Array.Empty<StudentDirectoryEntry>();
        }

        var normalized = searchTerm.Trim();
        var lowered = normalized.ToLowerInvariant();

        // Load all students using ListAsync (which uses raw SQL with AES_DECRYPT)
        var allStudents = await _studentRepository.ListAsync(cancellationToken);
        
        // Filter and project in memory
        var results = allStudents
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

        return results;
    }

    public async Task<IReadOnlyList<StudentDirectoryEntry>> ListByDisciplineAsync(
        int disciplineId,
        CancellationToken cancellationToken = default)
    {
        // Get student IDs enrolled in the discipline
        var studentIds = await GetEnrolledStudentIdsForDisciplineAsync(disciplineId, cancellationToken);
        
        if (studentIds.Count == 0)
        {
            return Array.Empty<StudentDirectoryEntry>();
        }

        // Load all students using ListAsync (which uses raw SQL with AES_DECRYPT)
        var allStudents = await _studentRepository.ListAsync(cancellationToken);
        
        // Filter and project in memory
        var students = allStudents
            .Where(student => studentIds.Contains(student.Id))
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

    private async Task<HashSet<int>> GetEnrolledStudentIdsForDisciplineAsync(int disciplineId, CancellationToken cancellationToken)
    {
        var plans = await _curriculumPlanRepository.ListAsync(
            plan => plan.Type == CurriculumPlanType.Discipline
                    && plan.DisciplineId == disciplineId
                    && plan.SpecialityId.HasValue
                    && plan.EnrollYear.HasValue,
            cancellationToken);

        var studentIds = new HashSet<int>();

        // Load all students using ListAsync (which uses raw SQL with AES_DECRYPT)
        var allStudents = await _studentRepository.ListAsync(cancellationToken);
        
        foreach (var plan in plans)
        {
            // Filter in memory to get only IDs
            var ids = allStudents
                .Where(student => student.SpecialityId == plan.SpecialityId && student.EnrollYear == plan.EnrollYear)
                .Select(student => student.Id);

            foreach (var id in ids)
            {
                studentIds.Add(id);
            }
        }

        return studentIds;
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


