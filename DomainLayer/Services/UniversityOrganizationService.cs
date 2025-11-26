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

public class UniversityOrganizationService : IUniversityOrganizationService
{
    private readonly IUniversityOrganizationRepository _organizationRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly ICurriculumPlanRepository _curriculumPlanRepository;
    private readonly ITeacherOccupationRepository _teacherOccupationRepository;
    private readonly IDomainEventDispatcher _eventDispatcher;

    public UniversityOrganizationService(
        IUniversityOrganizationRepository organizationRepository,
        IStudentRepository studentRepository,
        ICurriculumPlanRepository curriculumPlanRepository,
        ITeacherOccupationRepository teacherOccupationRepository,
        IDomainEventDispatcher eventDispatcher)
    {
        _organizationRepository = organizationRepository;
        _studentRepository = studentRepository;
        _curriculumPlanRepository = curriculumPlanRepository;
        _teacherOccupationRepository = teacherOccupationRepository;
        _eventDispatcher = eventDispatcher;
    }

    public async Task<IReadOnlyList<UniversityOrganizationNode>> GetHierarchyAsync(
        int? rootOrganizationId,
        CancellationToken cancellationToken = default)
    {
        var organizations = await _organizationRepository.ListAsync(cancellationToken);
        if (rootOrganizationId.HasValue && organizations.All(org => org.Id != rootOrganizationId.Value))
        {
            throw new NotFoundException($"Organization {rootOrganizationId.Value} was not found.");
        }

        var lookup = organizations
            .GroupBy(org => org.ParentId)
            .ToDictionary(group => group.Key, group => group.ToList());

        var roots = rootOrganizationId.HasValue
            ? organizations.Where(org => org.Id == rootOrganizationId.Value).ToList()
            : lookup.TryGetValue(null, out var topLevel)
                ? topLevel
                : new List<UniversityOrganization>();

        return roots
            .Select(org => BuildNode(org, lookup))
            .OrderBy(node => node.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<IReadOnlyList<UniversityOrganization>> ListByTypeAsync(
        UniversityOrganizationType type,
        int? parentId,
        CancellationToken cancellationToken = default)
    {
        if (parentId.HasValue)
        {
            var parent = await _organizationRepository.GetByIdAsync(parentId.Value, cancellationToken)
                         ?? throw new NotFoundException($"Organization {parentId.Value} was not found.");

            if (!IsAllowedParent(type, parent.Type))
            {
                throw new DomainException($"{type.Value} must have a parent of type {ExpectedParentTypeName(type)}.");
            }
        }

        var items = _organizationRepository.Query()
            .Where(org => org.Type == type && (!parentId.HasValue || org.ParentId == parentId))
            .OrderBy(org => org.Name)
            .ToList();

        return items;
    }

    public async Task<UniversityOrganization> CreateAsync(
        UniversityOrganizationCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new DomainException("Request cannot be null.");
        }

        var normalizedName = NormalizeName(request.Name);
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            throw new DomainException("Organization name is required.");
        }

        UniversityOrganization? parent = null;
        if (request.ParentId.HasValue)
        {
            parent = await _organizationRepository.GetByIdAsync(request.ParentId.Value, cancellationToken)
                     ?? throw new NotFoundException($"Organization {request.ParentId.Value} was not found.");
        }

        ValidateParentRequirement(request.Type, parent);
        await EnsureUniqueNameAsync(normalizedName, request.Type, request.ParentId, null, cancellationToken);

        var organization = new UniversityOrganization
        {
            Name = normalizedName,
            ParentId = request.ParentId,
            Type = request.Type
        };

        await _organizationRepository.AddAsync(organization, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new OrganizationStructureChangedEvent(
                organization.Id,
                OrganizationChangeKind.Created,
                request.Type,
                organization.ParentId,
                DateTime.UtcNow),
            cancellationToken);

        return organization;
    }

    public async Task<UniversityOrganization> UpdateAsync(
        int organizationId,
        UniversityOrganizationUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var organization = await _organizationRepository.GetByIdAsync(organizationId, cancellationToken)
                          ?? throw new NotFoundException($"Organization {organizationId} was not found.");

        var normalizedName = NormalizeName(request.Name);
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            throw new DomainException("Organization name is required.");
        }

        var currentType = organization.Type;
        var targetType = request.Type ?? currentType;
        var targetParentId = request.ParentId ?? organization.ParentId;

        UniversityOrganization? parent = null;
        if (targetParentId.HasValue)
        {
            if (targetParentId.Value == organizationId)
            {
                throw new DomainException("Organization cannot be its own parent.");
            }

            parent = await _organizationRepository.GetByIdAsync(targetParentId.Value, cancellationToken)
                     ?? throw new NotFoundException($"Organization {targetParentId.Value} was not found.");
        }

        ValidateParentRequirement(targetType, parent);
        await EnsureNoCyclesAsync(organizationId, targetParentId, cancellationToken);
        await EnsureUniqueNameAsync(normalizedName, targetType, targetParentId, organizationId, cancellationToken);

        organization.Name = normalizedName;
        organization.Type = targetType;
        organization.ParentId = targetParentId;

        await _organizationRepository.UpdateAsync(organization, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new OrganizationStructureChangedEvent(
                organization.Id,
                OrganizationChangeKind.Updated,
                targetType,
                organization.ParentId,
                DateTime.UtcNow),
            cancellationToken);

        return organization;
    }

    public async Task RemoveAsync(
        int organizationId,
        CancellationToken cancellationToken = default)
    {
        var organization = await _organizationRepository.GetByIdAsync(organizationId, cancellationToken)
                          ?? throw new NotFoundException($"Organization {organizationId} was not found.");

        var hasChildren = _organizationRepository.Query().Any(org => org.ParentId == organizationId);
        if (hasChildren)
        {
            throw new DomainException("Organization still has child nodes and cannot be removed.");
        }

        await EnsureNoStudentDependenciesAsync(organizationId);
        await EnsureNoCurriculumDependenciesAsync(organizationId);
        await EnsureNoTeacherOccupationDependenciesAsync(organizationId);

        await _organizationRepository.RemoveAsync(organization, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new OrganizationStructureChangedEvent(
                organization.Id,
                OrganizationChangeKind.Deleted,
                organization.Type,
                organization.ParentId,
                DateTime.UtcNow),
            cancellationToken);
    }

    private static UniversityOrganizationNode BuildNode(
        UniversityOrganization organization,
        IDictionary<int?, List<UniversityOrganization>> lookup)
    {
        var children = lookup.TryGetValue(organization.Id, out var childList)
            ? childList
                .Select(child => BuildNode(child, lookup))
                .OrderBy(node => node.Name, StringComparer.OrdinalIgnoreCase)
                .ToList()
            : new List<UniversityOrganizationNode>();

        return new UniversityOrganizationNode(
            organization.Id,
            organization.Name,
            organization.Type,
            organization.ParentId,
            children);
    }

    private static string NormalizeName(string name) => name?.Trim() ?? string.Empty;

    private Task EnsureUniqueNameAsync(
        string normalizedName,
        UniversityOrganizationType type,
        int? parentId,
        int? excludeOrganizationId,
        CancellationToken cancellationToken)
    {
        var siblings = _organizationRepository.Query()
            .Where(org => org.ParentId == parentId && org.Type == type)
            .ToList();

        var duplicate = siblings.Any(org =>
            (!excludeOrganizationId.HasValue || org.Id != excludeOrganizationId.Value) &&
            string.Equals(org.Name, normalizedName, StringComparison.OrdinalIgnoreCase));

        if (duplicate)
        {
            throw new DomainException($"Organization '{normalizedName}' already exists under the selected parent.");
        }

        return Task.CompletedTask;
    }

    private static void ValidateParentRequirement(UniversityOrganizationType childType, UniversityOrganization? parent)
    {
        if (childType == UniversityOrganizationType.Faculty)
        {
            if (parent is not null)
            {
                throw new DomainException("Faculty cannot have a parent organization.");
            }

            return;
        }

        if (parent is null)
        {
            throw new DomainException($"{childType.Value} must have a parent of type {ExpectedParentTypeName(childType)}.");
        }

        if (!IsAllowedParent(childType, parent.Type))
        {
            throw new DomainException($"{childType.Value} must have a parent of type {ExpectedParentTypeName(childType)}.");
        }
    }

    private static bool IsAllowedParent(UniversityOrganizationType childType, UniversityOrganizationType parentType) =>
        childType switch
        {
            var type when type == UniversityOrganizationType.Department => parentType == UniversityOrganizationType.Faculty,
            var type when type == UniversityOrganizationType.Speciality => parentType == UniversityOrganizationType.Department,
            var type when type == UniversityOrganizationType.Group => parentType == UniversityOrganizationType.Speciality,
            _ => false
        };

    private static string ExpectedParentTypeName(UniversityOrganizationType type) =>
        type switch
        {
            var t when t == UniversityOrganizationType.Department => UniversityOrganizationType.Faculty.Value,
            var t when t == UniversityOrganizationType.Speciality => UniversityOrganizationType.Department.Value,
            var t when t == UniversityOrganizationType.Group => UniversityOrganizationType.Speciality.Value,
            _ => "невідомо"
        };

    private async Task EnsureNoCyclesAsync(
        int organizationId,
        int? targetParentId,
        CancellationToken cancellationToken)
    {
        if (!targetParentId.HasValue)
        {
            return;
        }

        var organizations = await _organizationRepository.ListAsync(cancellationToken);
        var lookup = organizations
            .GroupBy(org => org.ParentId)
            .ToDictionary(group => group.Key, group => group.ToList());

        var descendants = new HashSet<int>();
        var stack = new Stack<int>();
        stack.Push(organizationId);

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (lookup.TryGetValue(current, out var children))
            {
                foreach (var child in children)
                {
                    if (descendants.Add(child.Id))
                    {
                        stack.Push(child.Id);
                    }
                }
            }
        }

        if (descendants.Contains(targetParentId.Value))
        {
            throw new DomainException("Cannot assign a descendant organization as the parent.");
        }
    }

    private async Task EnsureNoStudentDependenciesAsync(int organizationId)
    {
        // Load all students using ListAsync (which uses raw SQL with AES_DECRYPT)
        var allStudents = await _studentRepository.ListAsync();
        
        // Check in memory
        var hasStudentReferences = allStudents
            .Any(student => student.GroupId == organizationId || student.SpecialityId == organizationId);

        if (hasStudentReferences)
        {
            throw new DomainException("Organization is referenced by students and cannot be removed.");
        }
    }

    private Task EnsureNoCurriculumDependenciesAsync(int organizationId)
    {
        var hasCurriculumReferences = _curriculumPlanRepository.Query()
            .Any(plan => plan.SpecialityId == organizationId);

        if (hasCurriculumReferences)
        {
            throw new DomainException("Organization is referenced by curriculum plans and cannot be removed.");
        }

        return Task.CompletedTask;
    }

    private Task EnsureNoTeacherOccupationDependenciesAsync(int organizationId)
    {
        var hasTeacherReferences = _teacherOccupationRepository.Query()
            .Any(occupation => occupation.OrganizationId == organizationId);

        if (hasTeacherReferences)
        {
            throw new DomainException("Organization is referenced by teacher occupations and cannot be removed.");
        }

        return Task.CompletedTask;
    }

}



