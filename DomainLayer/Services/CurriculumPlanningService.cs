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

public class CurriculumPlanningService : ICurriculumPlanningService
{
    private readonly ICurriculumPlanRepository _curriculumPlanRepository;
    private readonly IDisciplineRepository _disciplineRepository;
    private readonly IUniversityOrganizationRepository _universityOrganizationRepository;
    private readonly IDomainEventDispatcher _eventDispatcher;

    public CurriculumPlanningService(
        ICurriculumPlanRepository curriculumPlanRepository,
        IDisciplineRepository disciplineRepository,
        IUniversityOrganizationRepository universityOrganizationRepository,
        IDomainEventDispatcher eventDispatcher)
    {
        _curriculumPlanRepository = curriculumPlanRepository;
        _disciplineRepository = disciplineRepository;
        _universityOrganizationRepository = universityOrganizationRepository;
        _eventDispatcher = eventDispatcher;
    }

    public async Task<IReadOnlyList<CurriculumPlanNode>> GetCurriculumAsync(int specialityId, int enrollYear, CancellationToken cancellationToken = default)
    {
        var nodesForYear = await _curriculumPlanRepository.ListAsync(
            cp => cp.EnrollYear == enrollYear,
            cancellationToken);

        return BuildHierarchy(nodesForYear, specialityId, null);
    }

    public async Task<IReadOnlyList<CurriculumPlanNode>> GetCurriculumForYearAsync(int enrollYear, CancellationToken cancellationToken = default)
    {
        var nodesForYear = await _curriculumPlanRepository.ListAsync(
            cp => cp.EnrollYear == enrollYear,
            cancellationToken);

        return BuildHierarchy(nodesForYear, null, null);
    }

    public async Task<IReadOnlyList<CurriculumPlanNode>> GetFullCurriculumAsync(CancellationToken cancellationToken = default)
    {
        var allNodes = await _curriculumPlanRepository.ListAsync(cancellationToken);
        return BuildHierarchy(allNodes, null, null);
    }

    public async Task<IReadOnlyList<CurriculumPlanNode>> GetCurrentSemesterCurriculumAsync(int specialityId, int enrollYear, CancellationToken cancellationToken = default)
    {
        // Match MySQL logic: find current semester ID(s) and filter disciplines by ParentId
        // MySQL: cp.ParentId = GetCurrentSemesterCPId(s.SpecialityId, s.EnrollYear)
        var nodesForYear = await _curriculumPlanRepository.ListAsync(
            cp => cp.EnrollYear == enrollYear,
            cancellationToken);

        var seasonFilter = BuildSemesterSeasonFilter(DateTime.UtcNow, enrollYear);
        
        // Find semester nodes that match the current semester criteria
        var currentSemesterIds = nodesForYear
            .Where(cp => cp.Type == CurriculumPlanType.Semester && seasonFilter(cp))
            .Select(cp => cp.Id)
            .ToList();

        if (currentSemesterIds.Count == 0)
        {
            return Array.Empty<CurriculumPlanNode>();
        }

        // Filter disciplines where ParentId is in the current semester IDs
        // This matches MySQL: cp.ParentId = GetCurrentSemesterCPId(...)
        var disciplineIds = nodesForYear
            .Where(cp => 
                cp.Type == CurriculumPlanType.Discipline && 
                cp.ParentId.HasValue && 
                currentSemesterIds.Contains(cp.ParentId.Value) &&
                cp.SpecialityId == specialityId)
            .Select(cp => cp.Id)
            .ToHashSet();

        // Build set of all nodes to include: disciplines + their parents (semesters + intake years)
        var nodesToInclude = new HashSet<int>(disciplineIds);
        nodesToInclude.UnionWith(currentSemesterIds);

        // Add parent intake year nodes for the current semesters
        var semesterNodes = nodesForYear.Where(cp => currentSemesterIds.Contains(cp.Id)).ToList();
        foreach (var semester in semesterNodes)
        {
            if (semester.ParentId.HasValue)
            {
                nodesToInclude.Add(semester.ParentId.Value);
            }
        }

        // Filter to only include the necessary nodes
        var filteredNodes = nodesForYear
            .Where(cp => nodesToInclude.Contains(cp.Id))
            .ToList();

        return BuildHierarchy(filteredNodes, specialityId, null);
    }

    public async Task<CurriculumPlan> CreateNodeAsync(CurriculumPlanCreateRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        ValidateName(request.Name);

        CurriculumPlan? parent = null;

        if (request.ParentId.HasValue)
        {
            parent = await _curriculumPlanRepository.GetByIdAsync(request.ParentId.Value, cancellationToken)
                     ?? throw new NotFoundException($"Parent curriculum node {request.ParentId.Value} was not found.");
        }

        await ValidateCreateRequestAsync(request, parent, cancellationToken);

        var node = new CurriculumPlan
        {
            Name = request.Name.Trim(),
            Type = request.Type,
            ParentId = request.ParentId,
            SpecialityId = request.SpecialityId,
            DisciplineId = request.DisciplineId,
            EnrollYear = request.EnrollYear,
            PlannedHours = request.PlannedHours
        };

        await _curriculumPlanRepository.AddAsync(node, cancellationToken);
        await _eventDispatcher.DispatchAsync(new CurriculumPlanNodeCreatedEvent(node, DateTime.UtcNow), cancellationToken);

        return node;
    }

    public async Task<CurriculumPlan> UpdateNodeAsync(int nodeId, CurriculumPlanUpdateRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        ValidateName(request.Name);

        var node = await _curriculumPlanRepository.GetByIdAsync(nodeId, cancellationToken)
                   ?? throw new NotFoundException($"Curriculum node {nodeId} was not found.");

        await ValidateUpdateRequestAsync(node, request, cancellationToken);

        node.Name = request.Name.Trim();
        node.PlannedHours = request.PlannedHours;

        if (node.Type == CurriculumPlanType.Discipline)
        {
            node.DisciplineId = request.DisciplineId;
        }

        await _curriculumPlanRepository.UpdateAsync(node, cancellationToken);
        await _eventDispatcher.DispatchAsync(new CurriculumPlanNodeUpdatedEvent(node, DateTime.UtcNow), cancellationToken);

        return node;
    }

    public async Task RemoveNodeAsync(int nodeId, CancellationToken cancellationToken = default)
    {
        var node = await _curriculumPlanRepository.GetByIdAsync(nodeId, cancellationToken)
                   ?? throw new NotFoundException($"Curriculum node {nodeId} was not found.");

        var hasChildren = _curriculumPlanRepository.Query().Any(cp => cp.ParentId == nodeId);
        if (hasChildren)
        {
            throw new DomainException("Cannot delete a curriculum node that still has children.");
        }

        await _curriculumPlanRepository.RemoveAsync(node, cancellationToken);
        await _eventDispatcher.DispatchAsync(new CurriculumPlanNodeDeletedEvent(node.Id, DateTime.UtcNow), cancellationToken);
    }

    private async Task ValidateCreateRequestAsync(CurriculumPlanCreateRequest request, CurriculumPlan? parent, CancellationToken cancellationToken)
    {
        switch (request.Type.Value)
        {
            case "рік набору":
                if (request.ParentId.HasValue)
                {
                    throw new DomainException("Intake year nodes cannot have a parent.");
                }

                if (!request.EnrollYear.HasValue)
                {
                    throw new DomainException("Enroll year must be provided for intake year nodes.");
                }

                await EnsureUniqueNameAsync(null, request.Name, request.Type, request.EnrollYear, cancellationToken);
                break;
            case "семестр":
                if (parent is null || parent.Type != CurriculumPlanType.IntakeYear)
                {
                    throw new DomainException("Semester nodes must be created beneath an intake year node.");
                }

                EnsureEnrollYear(parent.EnrollYear, request.EnrollYear);
                await EnsureUniqueNameAsync(parent.Id, request.Name, request.Type, parent.EnrollYear, cancellationToken);
                break;
            case "дисципліна":
                if (parent is null || parent.Type != CurriculumPlanType.Semester)
                {
                    throw new DomainException("Discipline nodes must be created beneath a semester node.");
                }

                if (!request.DisciplineId.HasValue)
                {
                    throw new DomainException("Discipline nodes must specify a discipline identifier.");
                }

                if (!request.SpecialityId.HasValue)
                {
                    throw new DomainException("Discipline nodes must specify a speciality identifier.");
                }

                await EnsureDisciplineExistsAsync(request.DisciplineId.Value, cancellationToken);
            await EnsureSpecialityExistsAsync(request.SpecialityId.Value, cancellationToken);
                EnsureEnrollYear(parent.EnrollYear, request.EnrollYear);
                await EnsureUniqueDisciplineAsync(parent.Id, request.DisciplineId.Value, cancellationToken);
                break;
            default:
                throw new DomainException($"Unsupported curriculum plan type '{request.Type}'.");
        }
    }

    private async Task ValidateUpdateRequestAsync(CurriculumPlan node, CurriculumPlanUpdateRequest request, CancellationToken cancellationToken)
    {
        if (node.Type == CurriculumPlanType.Discipline)
        {
            if (!request.DisciplineId.HasValue)
            {
                throw new DomainException("Discipline nodes must specify a discipline identifier.");
            }

            if (!request.SpecialityId.HasValue)
            {
                throw new DomainException("Discipline nodes must specify a speciality identifier.");
            }

            await EnsureDisciplineExistsAsync(request.DisciplineId.Value, cancellationToken);
            await EnsureSpecialityExistsAsync(request.SpecialityId.Value, cancellationToken);
            await EnsureUniqueDisciplineAsync(node.ParentId, request.DisciplineId.Value, cancellationToken, node.Id);
            node.SpecialityId = request.SpecialityId;
        }
        else
        {
            await EnsureUniqueNameAsync(node.ParentId, request.Name, node.Type, node.EnrollYear, cancellationToken, node.Id);
        }
    }

    private async Task EnsureDisciplineExistsAsync(int disciplineId, CancellationToken cancellationToken)
    {
        var discipline = await _disciplineRepository.GetByIdAsync(disciplineId, cancellationToken);
        if (discipline is null)
        {
            throw new NotFoundException($"Discipline {disciplineId} was not found.");
        }
    }

    private async Task EnsureSpecialityExistsAsync(int specialityId, CancellationToken cancellationToken)
    {
        var speciality = await _universityOrganizationRepository.GetByIdAsync(specialityId, cancellationToken)
                        ?? throw new NotFoundException($"University organization {specialityId} was not found.");

        if (speciality.Type != UniversityOrganizationType.Speciality)
        {
            throw new DomainException($"Organization {specialityId} is not a speciality node.");
        }
    }

    private async Task EnsureUniqueDisciplineAsync(int? parentId, int disciplineId, CancellationToken cancellationToken, int? excludingId = null)
    {
        var siblings = await _curriculumPlanRepository.ListAsync(
            cp => cp.ParentId == parentId
                  && cp.Type == CurriculumPlanType.Discipline
                  && cp.DisciplineId == disciplineId
                  && (!excludingId.HasValue || cp.Id != excludingId.Value),
            cancellationToken);

        if (siblings.Count > 0)
        {
            throw new DomainException("Discipline node already exists beneath the selected semester.");
        }
    }

    private async Task EnsureUniqueNameAsync(
        int? parentId,
        string name,
        CurriculumPlanType type,
        int? enrollYear,
        CancellationToken cancellationToken,
        int? excludingId = null)
    {
        var trimmedName = name.Trim();

        var siblings = await _curriculumPlanRepository.ListAsync(
            cp => cp.ParentId == parentId
                  && cp.Type == type
                  && cp.Name == trimmedName
                  && (!excludingId.HasValue || cp.Id != excludingId.Value)
                  && (!enrollYear.HasValue || !cp.EnrollYear.HasValue || cp.EnrollYear == enrollYear),
            cancellationToken);

        if (siblings.Count > 0)
        {
            throw new DomainException("Duplicate curriculum node detected under the selected parent.");
        }
    }

    private static IReadOnlyList<CurriculumPlanNode> BuildHierarchy(IEnumerable<CurriculumPlan> nodes, int? specialityFilter, Func<CurriculumPlan, bool>? semesterPredicate)
    {
        var nodeList = nodes.ToList();
        if (nodeList.Count == 0)
        {
            return Array.Empty<CurriculumPlanNode>();
        }

        var map = nodeList.ToDictionary(cp => cp.Id);

        var roots = map.Values
            .Where(cp => !cp.ParentId.HasValue)
            .OrderBy(cp => cp.Name)
            .ToList();

        if (roots.Count == 0)
        {
            return Array.Empty<CurriculumPlanNode>();
        }

        var result = new List<CurriculumPlanNode>();

        foreach (var root in roots)
        {
            var node = BuildFilteredNode(root, map, specialityFilter, semesterPredicate);
            if (node is not null)
            {
                result.Add(node);
            }
        }

        return result;
    }

    private static CurriculumPlanNode? BuildFilteredNode(
        CurriculumPlan node,
        IDictionary<int, CurriculumPlan> nodes,
        int? specialityFilter,
        Func<CurriculumPlan, bool>? semesterPredicate)
    {
        if (node.Type == CurriculumPlanType.Discipline)
        {
            if (specialityFilter.HasValue && node.SpecialityId != specialityFilter.Value)
            {
                return null;
            }
        }

        if (node.Type == CurriculumPlanType.Semester && semesterPredicate is not null && !semesterPredicate(node))
        {
            return null;
        }

        var childNodes = nodes.Values
            .Where(child => child.ParentId == node.Id)
            .OrderBy(child => child.Type.Value)
            .ThenBy(child => child.Name)
            .Select(child => BuildFilteredNode(child, nodes, specialityFilter, semesterPredicate))
            .Where(child => child is not null)
            .Select(child => child!)
            .ToList();

        if (node.Type == CurriculumPlanType.Discipline || childNodes.Count > 0 || node.Type == CurriculumPlanType.IntakeYear)
        {
            return new CurriculumPlanNode(
                node.Id,
                node.Name,
                node.Type,
                node.SpecialityId,
                node.DisciplineId,
                node.EnrollYear,
                node.PlannedHours,
                childNodes);
        }

        return null;
    }

    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Name must be provided.");
        }
    }

    private static void EnsureEnrollYear(int? parentYear, int? childYear)
    {
        if (!parentYear.HasValue)
        {
            throw new DomainException("Parent node does not specify an enroll year.");
        }

        if (!childYear.HasValue)
        {
            throw new DomainException("Enroll year must be provided.");
        }

        if (parentYear != childYear)
        {
            throw new DomainException("Child enroll year must match the parent enroll year.");
        }
    }

    private static Func<CurriculumPlan, bool> BuildSemesterSeasonFilter(DateTime referenceDate, int enrollYear)
    {
        var month = referenceDate.Month;
        var year = referenceDate.Year;
        var isAutumn = month >= 9 || month <= 1;
        
        // Calculate course number: (current year - enroll year + 1)
        // This matches MySQL: (YEAR(CURDATE()) - p_enroll_year + 1)
        var courseNumber = year - enrollYear + 1;
        var courseNumberStr = courseNumber.ToString();

        return semester =>
        {
            var name = semester.Name ?? string.Empty;
            var normalized = name.ToLowerInvariant();

            // Check course year: semester name should start with course number
            // This matches MySQL: cpp.Name LIKE CONCAT((YEAR(CURDATE()) - p_enroll_year + 1), '%')
            // The LIKE pattern means the name should START with the course number
            // Actual format in DB: "5 - Осінній семестр" (with spaces around dash)
            // The name starts with the course number, optionally followed by spaces, dash, spaces
            // Examples: "5 - Осінній семестр", "1 - Весняний семестр", "1-й курс, Осінній"
            
            // First check if name starts with course number (handles "5 - Осінній", "5- Осінній", "5 Осінній", etc.)
            if (!name.StartsWith(courseNumberStr, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            
            // Additional check: after the course number, there should be optional spaces/dash/space
            // This ensures we match "5 - Осінній" but not "15 - Осінній" when courseNumber is 5
            var afterNumber = name.Substring(courseNumberStr.Length);
            var normalizedAfter = afterNumber.ToLowerInvariant().TrimStart();
            
            // After the number, it should be: optional spaces, optional dash, optional spaces, then text
            // Valid patterns: " - Осінній", "- Осінній", " -Осінній", "-Осінній", " Осінній", "Осінній"
            // Also check that we're not matching part of a longer number (e.g., "5" in "15 - Осінній")
            if (name.Length > courseNumberStr.Length)
            {
                var nextChar = name[courseNumberStr.Length];
                // If next char is a digit, we matched part of a longer number, so reject
                if (char.IsDigit(nextChar))
                {
                    return false;
                }
            }

            // Check season: match MySQL logic
            // MySQL: ((MONTH(CURDATE()) IN (9,10,11,12,1)) AND cpp.Name LIKE '%Осінній%')
            //        OR ((MONTH(CURDATE()) BETWEEN 2 AND 8) AND cpp.Name LIKE '%Весняний%')
            if (isAutumn)
            {
                return normalized.Contains("осін") || normalized.Contains("осен") || normalized.Contains("autumn") || normalized.Contains("fall");
            }

            return normalized.Contains("весн") || normalized.Contains("spring");
        };
    }
}


