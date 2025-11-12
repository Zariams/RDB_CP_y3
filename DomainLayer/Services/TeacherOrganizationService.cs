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

public class TeacherOrganizationService : ITeacherOrganizationService
{
    private readonly ITeacherOccupationRepository _teacherOccupationRepository;
    private readonly ITeacherRepository _teacherRepository;
    private readonly IUniversityOrganizationRepository _organizationRepository;
    private readonly IDomainEventDispatcher _eventDispatcher;

    public TeacherOrganizationService(
        ITeacherOccupationRepository teacherOccupationRepository,
        ITeacherRepository teacherRepository,
        IUniversityOrganizationRepository organizationRepository,
        IDomainEventDispatcher eventDispatcher)
    {
        _teacherOccupationRepository = teacherOccupationRepository;
        _teacherRepository = teacherRepository;
        _organizationRepository = organizationRepository;
        _eventDispatcher = eventDispatcher;
    }

    public async Task AssignOccupationAsync(TeacherOccupationAssignRequest request, CancellationToken cancellationToken = default)
    {
        await EnsureTeacherExistsAsync(request.TeacherId, cancellationToken);
        await EnsureOrganizationExistsAsync(request.OrganizationId, cancellationToken);

        ValidateDates(request.StartDate, request.EndDate);
        EnsureNoOverlap(request.TeacherId, request.OrganizationId, request.OccupationType, request.StartDate, request.EndDate, null);

        if (request.OccupationType == TeacherOccupationType.Curator)
        {
            EnsureNoActiveCuratorForOrganization(request.OrganizationId, request.StartDate, request.EndDate, null);
        }

        var occupation = new TeacherOccupation
        {
            TeacherId = request.TeacherId,
            OrganizationId = request.OrganizationId,
            OccupationType = request.OccupationType,
            StartDate = request.StartDate.Date,
            EndDate = request.EndDate.HasValue ? request.EndDate.Value.Date : null
        };

        await _teacherOccupationRepository.AddAsync(occupation, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new TeacherAssignedToOrganizationEvent(occupation, DateTime.UtcNow),
            cancellationToken);
    }

    public async Task UpdateOccupationAsync(
        int teacherId,
        int organizationId,
        TeacherOccupationType occupationType,
        TeacherOccupationUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var occupation = GetOccupation(teacherId, organizationId, occupationType)
                         ?? throw new NotFoundException($"Occupation {teacherId}-{organizationId}-{occupationType.Value} was not found.");

        ValidateDates(request.StartDate, request.EndDate);
        EnsureNoOverlap(teacherId, organizationId, request.OccupationType, request.StartDate, request.EndDate, occupation);

        if (request.OccupationType == TeacherOccupationType.Curator)
        {
            EnsureNoActiveCuratorForOrganization(organizationId, request.StartDate, request.EndDate, occupation);
        }

        occupation.OccupationType = request.OccupationType;
        occupation.StartDate = request.StartDate.Date;
        occupation.EndDate = request.EndDate.HasValue ? request.EndDate.Value.Date : null;

        await _teacherOccupationRepository.UpdateAsync(occupation, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new TeacherOrganizationRoleUpdatedEvent(occupation, DateTime.UtcNow),
            cancellationToken);
    }

    public async Task CloseOccupationAsync(int teacherId, int organizationId, TeacherOccupationType occupationType, CancellationToken cancellationToken = default)
    {
        var occupation = GetOccupation(teacherId, organizationId, occupationType)
                         ?? throw new NotFoundException($"Occupation {teacherId}-{organizationId}-{occupationType.Value} was not found.");

        if (occupation.EndDate.HasValue && occupation.EndDate.Value.Date <= DateTime.UtcNow.Date)
        {
            throw new DomainException("Occupation is already closed.");
        }

        occupation.EndDate = DateTime.UtcNow.Date;

        await _teacherOccupationRepository.UpdateAsync(occupation, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new TeacherOrganizationRoleUpdatedEvent(occupation, DateTime.UtcNow),
            cancellationToken);
    }

    public async Task RemoveOccupationAsync(int teacherId, int organizationId, TeacherOccupationType occupationType, CancellationToken cancellationToken = default)
    {
        var occupation = GetOccupation(teacherId, organizationId, occupationType)
                         ?? throw new NotFoundException($"Occupation {teacherId}-{organizationId}-{occupationType.Value} was not found.");

        if (!occupation.EndDate.HasValue || occupation.EndDate.Value.Date > DateTime.UtcNow.Date)
        {
            throw new DomainException("Only closed occupations can be removed. Close the assignment first.");
        }

        await _teacherOccupationRepository.RemoveAsync(occupation, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new TeacherRemovedFromOrganizationEvent(occupation, DateTime.UtcNow),
            cancellationToken);
    }

    public async Task<IReadOnlyList<TeacherOccupationSummary>> GetTeacherOccupationsAsync(int teacherId, CancellationToken cancellationToken = default)
    {
        await EnsureTeacherExistsAsync(teacherId, cancellationToken);

        var organizations = await _organizationRepository.ListAsync(cancellationToken);
        var organizationLookup = organizations.ToDictionary(org => org.Id);
        var organizationPaths = BuildOrganizationPaths(organizationLookup);

        var occupations = _teacherOccupationRepository.Query(o => o.TeacherId == teacherId)
            .OrderBy(o => o.OrganizationId)
            .ThenBy(o => o.OccupationType.Value)
            .ThenByDescending(o => o.StartDate)
            .ToList();

        var teacher = await _teacherRepository.GetByIdAsync(teacherId, cancellationToken)
                      ?? throw new NotFoundException($"Teacher {teacherId} was not found.");

        var teacherName = ComposeTeacherName(teacher);

        var summaries = occupations
            .Select(o =>
            {
                var organization = organizationLookup[o.OrganizationId];
                return new TeacherOccupationSummary(
                    o.TeacherId,
                    teacherName,
                    o.OrganizationId,
                    organization.Name,
                    organizationPaths[o.OrganizationId],
                    o.OccupationType,
                    o.StartDate,
                    o.EndDate);
            })
            .ToList();

        return summaries;
    }

    public async Task<IReadOnlyList<TeacherOccupationSummary>> GetTeachersByOrganizationAsync(OrganizationTeacherQuery query, CancellationToken cancellationToken = default)
    {
        var organizations = await _organizationRepository.ListAsync(cancellationToken);
        var organizationLookup = organizations.ToDictionary(org => org.Id);

        if (!organizationLookup.ContainsKey(query.OrganizationId))
        {
            throw new NotFoundException($"Organization {query.OrganizationId} was not found.");
        }

        var organizationIds = ResolveOrganizationIds(query, organizationLookup);
        var organizationPaths = BuildOrganizationPaths(organizationLookup);

        var occupationQuery = _teacherOccupationRepository.Query(o => organizationIds.Contains(o.OrganizationId));
        if (query.OccupationFilter.HasValue)
        {
            var occupationType = query.OccupationFilter.Value;
            occupationQuery = occupationQuery.Where(o => o.OccupationType == occupationType);
        }

        var occupationItems = occupationQuery
            .OrderBy(o => o.OrganizationId)
            .ThenBy(o => o.OccupationType.Value)
            .ThenByDescending(o => o.StartDate)
            .ToList();

        var teacherIds = occupationItems.Select(o => o.TeacherId).Distinct().ToList();
        var teachers = _teacherRepository.Query(t => teacherIds.Contains(t.Id))
            .ToDictionary(t => t.Id);

        var summaries = occupationItems
            .Select(o =>
            {
                var organization = organizationLookup[o.OrganizationId];
                var teacher = teachers.TryGetValue(o.TeacherId, out var t) ? t : null;
                var teacherName = teacher is not null ? ComposeTeacherName(teacher) : string.Empty;

                return new TeacherOccupationSummary(
                    o.TeacherId,
                    teacherName,
                    o.OrganizationId,
                    organization.Name,
                    organizationPaths[o.OrganizationId],
                    o.OccupationType,
                    o.StartDate,
                    o.EndDate);
            })
            .ToList();

        return summaries;
    }

    private async Task EnsureTeacherExistsAsync(int teacherId, CancellationToken cancellationToken)
    {
        var teacher = await _teacherRepository.GetByIdAsync(teacherId, cancellationToken);
        if (teacher is null)
        {
            throw new NotFoundException($"Teacher {teacherId} was not found.");
        }
    }

    private async Task EnsureOrganizationExistsAsync(int organizationId, CancellationToken cancellationToken)
    {
        var organization = await _organizationRepository.GetByIdAsync(organizationId, cancellationToken);
        if (organization is null)
        {
            throw new NotFoundException($"Organization {organizationId} was not found.");
        }
    }

    private TeacherOccupation? GetOccupation(int teacherId, int organizationId, TeacherOccupationType occupationType) =>
        _teacherOccupationRepository.Query(o =>
                o.TeacherId == teacherId &&
                o.OrganizationId == organizationId &&
                o.OccupationType == occupationType)
            .FirstOrDefault();

    private void EnsureNoOverlap(int teacherId, int organizationId, TeacherOccupationType occupationType, DateTime startDate, DateTime? endDate, TeacherOccupation? current)
    {
        var candidateStart = startDate.Date;
        var candidateEnd = endDate.HasValue ? endDate.Value.Date : DateTime.MaxValue.Date;

        var overlaps = _teacherOccupationRepository.Query(o =>
                o.TeacherId == teacherId &&
                o.OrganizationId == organizationId &&
                o.OccupationType == occupationType)
            .ToList();

        foreach (var existing in overlaps)
        {
            if (current is not null && ReferenceEquals(existing, current))
            {
                continue;
            }

            var existingStart = (existing.StartDate ?? DateTime.UtcNow).Date;
            var existingEnd = (existing.EndDate ?? DateTime.MaxValue).Date;
            if (candidateStart <= existingEnd && existingStart <= candidateEnd)
            {
                throw new DomainException("Teacher already has an overlapping assignment for this organization and role.");
            }
        }
    }

    private void EnsureNoActiveCuratorForOrganization(int organizationId, DateTime startDate, DateTime? endDate, TeacherOccupation? current)
    {
        var candidateStart = startDate.Date;
        var candidateEnd = endDate.HasValue ? endDate.Value.Date : DateTime.MaxValue.Date;

        var overlaps = _teacherOccupationRepository.Query(o =>
                o.OrganizationId == organizationId &&
                o.OccupationType == TeacherOccupationType.Curator)
            .ToList();

        foreach (var existing in overlaps)
        {
            if (current is not null && ReferenceEquals(existing, current))
            {
                continue;
            }

            var existingStart = (existing.EndDate ?? DateTime.UtcNow).Date;
            var existingEnd = (existing.EndDate ?? DateTime.MaxValue).Date;
            if (candidateStart <= existingEnd && existingStart <= candidateEnd)
            {
                throw new DomainException("Organization already has an active curator during the requested period.");
            }
        }
    }

    private static void ValidateDates(DateTime startDate, DateTime? endDate)
    {
        if (startDate == default)
        {
            throw new DomainException("Start date is required.");
        }

        if (endDate.HasValue && endDate.Value.Date < startDate.Date)
        {
            throw new DomainException("End date cannot be earlier than start date.");
        }
    }

    private static IReadOnlyCollection<int> ResolveOrganizationIds(OrganizationTeacherQuery query, IDictionary<int, UniversityOrganization> organizations)
    {
        if (!query.IncludeDescendants)
        {
            return new[] { query.OrganizationId };
        }

        var lookup = organizations.Values
            .GroupBy(org => org.ParentId)
            .ToDictionary(group => group.Key, group => group.Select(o => o.Id).ToList());

        var result = new HashSet<int> { query.OrganizationId };
        var stack = new Stack<int>();
        stack.Push(query.OrganizationId);

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (lookup.TryGetValue(current, out var children))
            {
                foreach (var child in children)
                {
                    if (result.Add(child))
                    {
                        stack.Push(child);
                    }
                }
            }
        }

        return result;
    }

    private static Dictionary<int, string> BuildOrganizationPaths(IDictionary<int, UniversityOrganization> organizations)
    {
        var cache = new Dictionary<int, string>();

        foreach (var organization in organizations.Values)
        {
            cache[organization.Id] = BuildPath(organization.Id, organizations, cache);
        }

        return cache;
    }

    private static string BuildPath(int organizationId, IDictionary<int, UniversityOrganization> organizations, IDictionary<int, string> cache)
    {
        if (cache.TryGetValue(organizationId, out var cached))
        {
            return cached;
        }

        if (!organizations.TryGetValue(organizationId, out var organization))
        {
            return string.Empty;
        }

        if (organization.ParentId is null)
        {
            return organization.Name;
        }

        var parentPath = BuildPath(organization.ParentId.Value, organizations, cache);
        var path = string.IsNullOrEmpty(parentPath)
            ? organization.Name
            : $"{parentPath} / {organization.Name}";

        cache[organization.Id] = path;
        return path;
    }

    private static string ComposeTeacherName(Teacher teacher) =>
        string.Join(" ", new[]
        {
            teacher.LastName,
            teacher.FirstName,
            teacher.MiddleName
        }.Where(part => !string.IsNullOrWhiteSpace(part)));
}

