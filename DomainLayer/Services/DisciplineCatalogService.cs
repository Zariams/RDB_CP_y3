using System;
using System.Collections.Generic;
using System.Globalization;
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

public class DisciplineCatalogService : IDisciplineCatalogService
{
    private readonly IDisciplineRepository _disciplineRepository;
    private readonly ICurriculumPlanRepository _curriculumPlanRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly ITopicRepository _topicRepository;
    private readonly IClassSessionRepository _classSessionRepository;
    private readonly IStudentDisciplineMarkRepository _studentDisciplineMarkRepository;
    private readonly ITeacherDisciplineRoleRepository _teacherDisciplineRoleRepository;
    private readonly IDomainEventDispatcher _eventDispatcher;

    public DisciplineCatalogService(
        IDisciplineRepository disciplineRepository,
        ICurriculumPlanRepository curriculumPlanRepository,
        IStudentRepository studentRepository,
        ITopicRepository topicRepository,
        IClassSessionRepository classSessionRepository,
        IStudentDisciplineMarkRepository studentDisciplineMarkRepository,
        ITeacherDisciplineRoleRepository teacherDisciplineRoleRepository,
        IDomainEventDispatcher eventDispatcher)
    {
        _disciplineRepository = disciplineRepository;
        _curriculumPlanRepository = curriculumPlanRepository;
        _studentRepository = studentRepository;
        _topicRepository = topicRepository;
        _classSessionRepository = classSessionRepository;
        _studentDisciplineMarkRepository = studentDisciplineMarkRepository;
        _teacherDisciplineRoleRepository = teacherDisciplineRoleRepository;
        _eventDispatcher = eventDispatcher;
    }

    public async Task<Discipline> CreateDisciplineAsync(DisciplineCreateRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedName = NormalizeAndValidateName(request.Name);

        EnsureControlTypeIsKnown(request.ControlType);
        EnsureDisciplineNameIsUnique(normalizedName, null);

        var discipline = new Discipline
        {
            Name = normalizedName,
            ControlTypeId = request.ControlType.Value
        };

        await _disciplineRepository.AddAsync(discipline, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new DisciplineCreatedEvent(discipline, DateTime.UtcNow),
            cancellationToken);

        return discipline;
    }

    public async Task<Discipline> UpdateDisciplineAsync(int disciplineId, DisciplineUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var discipline = await _disciplineRepository.GetByIdAsync(disciplineId, cancellationToken)
                        ?? throw new NotFoundException($"Discipline {disciplineId} was not found.");

        var normalizedName = NormalizeAndValidateName(request.Name);
        EnsureControlTypeIsKnown(request.ControlType);
        EnsureDisciplineNameIsUnique(normalizedName, disciplineId);

        var hasChanges = false;

        if (!string.Equals(discipline.Name, normalizedName, StringComparison.Ordinal))
        {
            discipline.Name = normalizedName;
            hasChanges = true;
        }

        if (!string.Equals(discipline.ControlTypeId, request.ControlType.Value, StringComparison.Ordinal))
        {
            discipline.ControlTypeId = request.ControlType.Value;
            hasChanges = true;
        }

        if (hasChanges)
        {
            await _disciplineRepository.UpdateAsync(discipline, cancellationToken);

            await _eventDispatcher.DispatchAsync(
                new DisciplineUpdatedEvent(discipline, DateTime.UtcNow),
                cancellationToken);
        }

        return discipline;
    }

    public async Task DeleteDisciplineAsync(int disciplineId, CancellationToken cancellationToken = default)
    {
        var discipline = await _disciplineRepository.GetByIdAsync(disciplineId, cancellationToken)
                        ?? throw new NotFoundException($"Discipline {disciplineId} was not found.");

        EnsureDisciplineHasNoDependencies(disciplineId);

        await _disciplineRepository.RemoveAsync(discipline, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new DisciplineDeletedEvent(discipline.Id, discipline.Name, DateTime.UtcNow),
            cancellationToken);
    }

    public async Task<Discipline?> GetDisciplineAsync(int disciplineId, CancellationToken cancellationToken = default) =>
        await _disciplineRepository.GetByIdAsync(disciplineId, cancellationToken);

    public Task<IReadOnlyList<DisciplineSummary>> GetDisciplinesAsync(DisciplineSearchCriteria criteria, CancellationToken cancellationToken = default)
    {
        var query = _disciplineRepository.Query();

        if (!string.IsNullOrWhiteSpace(criteria.NameContains))
        {
            var lowered = criteria.NameContains.Trim().ToLowerInvariant();
            query = query.Where(d => d.Name.ToLower()!.Contains(lowered));
        }

        if (criteria.ControlType.HasValue)
        {
            var controlValue = criteria.ControlType.Value.Value;
            query = query.Where(d => d.ControlTypeId == controlValue);
        }

        var disciplines = query
            .OrderBy(d => d.Name)
            .Select(d => new DisciplineSummary(
                d.Id,
                d.Name,
                DisciplineControlType.From(d.ControlTypeId)))
            .ToList();

        return Task.FromResult<IReadOnlyList<DisciplineSummary>>(disciplines);
    }

    public async Task<IReadOnlyList<StudentSemesterDiscipline>> GetCurrentSemesterDisciplinesAsync(
        int studentId,
        DateTime? referenceDate = null,
        CancellationToken cancellationToken = default)
    {
        var student = await _studentRepository.GetByIdAsync(studentId, cancellationToken)
                      ?? throw new NotFoundException($"Student {studentId} was not found.");

        if (!student.SpecialityId.HasValue)
        {
            throw new DomainException("Student does not have an associated speciality; cannot resolve current semester disciplines.");
        }

        if (student.EnrollYear <= 0)
        {
            throw new DomainException("Student enrolment year is not defined correctly.");
        }

        var reference = (referenceDate ?? DateTime.UtcNow).Date;
        var isAutumnSemester = reference.Month >= 9 || reference.Month == 1;
        var course = Math.Max(1, reference.Year - student.EnrollYear + 1);

        var relevantPlans = _curriculumPlanRepository.Query(cp =>
                cp.SpecialityId == student.SpecialityId.Value
                && cp.EnrollYear == student.EnrollYear
                && (cp.Type == CurriculumPlanType.Semester || cp.Type == CurriculumPlanType.Discipline))
            .Select(cp => new
            {
                cp.Id,
                cp.ParentId,
                cp.Name,
                cp.Type,
                cp.PlannedHours,
                cp.DisciplineId
            })
            .ToList();

        if (relevantPlans.Count == 0)
        {
            return Array.Empty<StudentSemesterDiscipline>();
        }

        var semesterLookup = relevantPlans
            .Where(x => x.Type == CurriculumPlanType.Semester)
            .ToDictionary(x => x.Id, x => x.Name);

        var candidatePlans = relevantPlans
            .Where(x => x.Type == CurriculumPlanType.Discipline && x.ParentId.HasValue && x.DisciplineId.HasValue)
            .Select(x => new
            {
                PlanId = x.Id,
                x.ParentId,
                x.DisciplineId,
                x.PlannedHours
            })
            .ToList();

        if (candidatePlans.Count == 0)
        {
            return Array.Empty<StudentSemesterDiscipline>();
        }

        var matchingPlans = candidatePlans
            .Where(plan =>
                plan.ParentId.HasValue
                && semesterLookup.TryGetValue(plan.ParentId.Value, out var semesterName)
                && SemesterMatches(semesterName, isAutumnSemester, course))
            .ToList();

        if (matchingPlans.Count == 0)
        {
            return Array.Empty<StudentSemesterDiscipline>();
        }

        var disciplineIds = matchingPlans
            .Select(plan => plan.DisciplineId!.Value)
            .Distinct()
            .ToList();

        var disciplineMap = _disciplineRepository.Query(d => disciplineIds.Contains(d.Id))
            .Select(d => new
            {
                d.Id,
                d.Name,
                d.ControlTypeId
            })
            .ToDictionary(d => d.Id, d => d);

        var semesterDisciplines = matchingPlans
            .Where(plan => plan.ParentId.HasValue && disciplineMap.ContainsKey(plan.DisciplineId!.Value))
            .Select(plan =>
            {
                var semesterName = semesterLookup[plan.ParentId!.Value];
                var disciplineEntry = disciplineMap[plan.DisciplineId!.Value];

                return new StudentSemesterDiscipline(
                    plan.PlanId,
                    semesterName,
                    disciplineEntry.Id,
                    disciplineEntry.Name,
                    DisciplineControlType.From(disciplineEntry.ControlTypeId),
                    plan.PlannedHours);
            })
            .OrderBy(d => d.SemesterName, StringComparer.CurrentCulture)
            .ThenBy(d => d.DisciplineName, StringComparer.CurrentCulture)
            .ToList();

        return semesterDisciplines;
    }

    private static string NormalizeAndValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Discipline name is required.");
        }

        var trimmed = name.Trim();

        if (trimmed.Length > 50)
        {
            throw new DomainException("Discipline name must not exceed 50 characters.");
        }

        return trimmed;
    }

    private static void EnsureControlTypeIsKnown(DisciplineControlType controlType)
    {
        // Accessing Value ensures control type is initialized; From() would throw earlier if unknown.
        _ = controlType.Value;
    }

    private void EnsureDisciplineNameIsUnique(string name, int? existingDisciplineId)
    {
        var lowered = name.ToLowerInvariant();
        var query = _disciplineRepository.Query(d => d.Name.ToLower() == lowered);

        if (existingDisciplineId.HasValue)
        {
            query = query.Where(d => d.Id != existingDisciplineId.Value);
        }

        if (query.Any())
        {
            throw new DomainException($"Discipline '{name}' already exists.");
        }
    }

    private void EnsureDisciplineHasNoDependencies(int disciplineId)
    {
        if (_curriculumPlanRepository.Query(cp => cp.DisciplineId == disciplineId).Any())
        {
            throw new DomainException("Cannot delete discipline because it is referenced by curriculum plans.");
        }

        if (_topicRepository.Query(topic => topic.DisciplineId == disciplineId).Any())
        {
            throw new DomainException("Cannot delete discipline because topics exist for it.");
        }

        if (_classSessionRepository.Query(cls => cls.DisciplineId == disciplineId).Any())
        {
            throw new DomainException("Cannot delete discipline because classes exist for it.");
        }

        if (_studentDisciplineMarkRepository.Query(mark => mark.DisciplineId == disciplineId).Any())
        {
            throw new DomainException("Cannot delete discipline because student discipline marks exist for it.");
        }

        if (_teacherDisciplineRoleRepository.Query(role => role.DisciplineId == disciplineId).Any())
        {
            throw new DomainException("Cannot delete discipline because teacher discipline roles reference it.");
        }
    }

    private static bool SemesterMatches(string semesterName, bool isAutumnSemester, int course)
    {
        if (string.IsNullOrWhiteSpace(semesterName))
        {
            return false;
        }

        var normalized = semesterName.Trim().ToLowerInvariant();
        var seasonKeyword = isAutumnSemester ? "осін" : "весня";

        if (!normalized.Contains(seasonKeyword))
        {
            return false;
        }

        var courseString = course.ToString(CultureInfo.InvariantCulture);

        if (normalized.Any(char.IsDigit))
        {
            return normalized.Contains(courseString);
        }

        return true;
    }
}


