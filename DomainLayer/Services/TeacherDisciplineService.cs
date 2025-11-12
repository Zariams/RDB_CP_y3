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

public class TeacherDisciplineService : ITeacherDisciplineService
{
    private readonly ITeacherDisciplineRoleRepository _teacherDisciplineRoleRepository;
    private readonly ITeacherRepository _teacherRepository;
    private readonly IDisciplineRepository _disciplineRepository;
    private readonly ICurriculumPlanRepository _curriculumPlanRepository;
    private readonly IStudentDisciplineMarkRepository _studentDisciplineMarkRepository;
    private readonly IStudentClassMarkRepository _studentClassMarkRepository;
    private readonly IClassSessionRepository _classSessionRepository;
    private readonly IDomainEventDispatcher _eventDispatcher;

    public TeacherDisciplineService(
        ITeacherDisciplineRoleRepository teacherDisciplineRoleRepository,
        ITeacherRepository teacherRepository,
        IDisciplineRepository disciplineRepository,
        ICurriculumPlanRepository curriculumPlanRepository,
        IStudentDisciplineMarkRepository studentDisciplineMarkRepository,
        IStudentClassMarkRepository studentClassMarkRepository,
        IClassSessionRepository classSessionRepository,
        IDomainEventDispatcher eventDispatcher)
    {
        _teacherDisciplineRoleRepository = teacherDisciplineRoleRepository;
        _teacherRepository = teacherRepository;
        _disciplineRepository = disciplineRepository;
        _curriculumPlanRepository = curriculumPlanRepository;
        _studentDisciplineMarkRepository = studentDisciplineMarkRepository;
        _studentClassMarkRepository = studentClassMarkRepository;
        _classSessionRepository = classSessionRepository;
        _eventDispatcher = eventDispatcher;
    }

    public async Task AssignRoleAsync(TeacherDisciplineAssignRequest request, CancellationToken cancellationToken = default)
    {
        await EnsureTeacherExistsAsync(request.TeacherId, cancellationToken);
        await EnsureDisciplineExistsAsync(request.DisciplineId, cancellationToken);

        var existingAssignment = _teacherDisciplineRoleRepository.Query(r =>
            r.TeacherId == request.TeacherId &&
            r.DisciplineId == request.DisciplineId).FirstOrDefault();

        if (existingAssignment is not null)
        {
            throw new DomainException("Teacher is already assigned to this discipline.");
        }

        EnsureLecturerSlotAvailable(request.DisciplineId, request.Role, request.TeacherId);

        var assignment = new TeacherDisciplineRole
        {
            TeacherId = request.TeacherId,
            DisciplineId = request.DisciplineId,
            Role = request.Role
        };

        await _teacherDisciplineRoleRepository.AddAsync(assignment, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new TeacherAssignedToDisciplineEvent(assignment, DateTime.UtcNow),
            cancellationToken);
    }

    public async Task UpdateRoleAsync(int teacherId, int disciplineId, TeacherDisciplineUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var assignment = _teacherDisciplineRoleRepository.Query(r =>
                r.TeacherId == teacherId &&
                r.DisciplineId == disciplineId)
            .FirstOrDefault()
            ?? throw new NotFoundException($"Discipline assignment {teacherId}-{disciplineId} was not found.");

        if (assignment.Role == request.Role)
        {
            return;
        }

        EnsureLecturerSlotAvailable(disciplineId, request.Role, teacherId);

        assignment.Role = request.Role;

        await _teacherDisciplineRoleRepository.UpdateAsync(assignment, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new TeacherDisciplineRoleChangedEvent(assignment, DateTime.UtcNow),
            cancellationToken);
    }

    public async Task RemoveRoleAsync(int teacherId, int disciplineId, CancellationToken cancellationToken = default)
    {
        var assignment = _teacherDisciplineRoleRepository.Query(r =>
                r.TeacherId == teacherId &&
                r.DisciplineId == disciplineId)
            .FirstOrDefault()
            ?? throw new NotFoundException($"Discipline assignment {teacherId}-{disciplineId} was not found.");

        EnsureNoDependentMarks(teacherId, disciplineId);

        await _teacherDisciplineRoleRepository.RemoveAsync(assignment, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new TeacherRemovedFromDisciplineEvent(assignment, DateTime.UtcNow),
            cancellationToken);
    }

    public async Task<IReadOnlyList<TeacherDisciplineSummary>> GetTeacherRolesAsync(int teacherId, CancellationToken cancellationToken = default)
    {
        await EnsureTeacherExistsAsync(teacherId, cancellationToken);

        var assignments = _teacherDisciplineRoleRepository.Query(r => r.TeacherId == teacherId)
            .OrderBy(r => r.DisciplineId)
            .ToList();

        if (!assignments.Any())
        {
            return Array.Empty<TeacherDisciplineSummary>();
        }

        var disciplineIds = assignments.Select(a => a.DisciplineId).Distinct().ToList();
        var disciplines = _disciplineRepository.Query(d => disciplineIds.Contains(d.Id))
            .ToDictionary(d => d.Id);

        var teacher = await _teacherRepository.GetByIdAsync(teacherId, cancellationToken)
                      ?? throw new NotFoundException($"Teacher {teacherId} was not found.");
        var teacherName = ComposeTeacherName(teacher);

        var summaries = assignments
            .Select(a =>
            {
                var disciplineName = disciplines.TryGetValue(a.DisciplineId, out var discipline)
                    ? discipline.Name
                    : string.Empty;

                return new TeacherDisciplineSummary(
                    a.TeacherId,
                    teacherName,
                    a.DisciplineId,
                    disciplineName,
                    a.Role);
            })
            .ToList();

        return summaries;
    }

    public async Task<IReadOnlyList<TeacherDisciplineSummary>> GetTeachersByDisciplineAsync(DisciplineTeacherQuery query, CancellationToken cancellationToken = default)
    {
        await EnsureDisciplineExistsAsync(query.DisciplineId, cancellationToken);

        var disciplineIds = ResolveDisciplineIds(query);

        var assignments = _teacherDisciplineRoleRepository.Query(r => disciplineIds.Contains(r.DisciplineId))
            .ToList();

        if (!assignments.Any())
        {
            return Array.Empty<TeacherDisciplineSummary>();
        }

        var teacherIds = assignments.Select(a => a.TeacherId).Distinct().ToList();
        var teachers = _teacherRepository.Query(t => teacherIds.Contains(t.Id))
            .ToDictionary(t => t.Id);

        var disciplineNames = _disciplineRepository.Query(d => disciplineIds.Contains(d.Id))
            .ToDictionary(d => d.Id);

        var searchTerm = query.SearchTerm?.Trim();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var lowered = searchTerm.ToLowerInvariant();
            teacherIds = teachers.Values
                .Where(t => MatchesSearch(t, lowered))
                .Select(t => t.Id)
                .ToList();

            assignments = assignments
                .Where(a => teacherIds.Contains(a.TeacherId))
                .ToList();
        }

        var summaries = assignments
            .OrderBy(a => a.DisciplineId)
            .ThenBy(a => a.Role.Value)
            .ThenBy(a => teachers.TryGetValue(a.TeacherId, out var t) ? t.LastName : string.Empty, StringComparer.OrdinalIgnoreCase)
            .Select(a =>
            {
                var teacher = teachers.TryGetValue(a.TeacherId, out var t) ? t : null;
                var teacherName = teacher is not null ? ComposeTeacherName(teacher) : string.Empty;
                var disciplineName = disciplineNames.TryGetValue(a.DisciplineId, out var discipline)
                    ? discipline.Name
                    : string.Empty;

                return new TeacherDisciplineSummary(
                    a.TeacherId,
                    teacherName,
                    a.DisciplineId,
                    disciplineName,
                    a.Role);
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

    private async Task EnsureDisciplineExistsAsync(int disciplineId, CancellationToken cancellationToken)
    {
        var discipline = await _disciplineRepository.GetByIdAsync(disciplineId, cancellationToken);
        if (discipline is null)
        {
            throw new NotFoundException($"Discipline {disciplineId} was not found.");
        }
    }

    private void EnsureLecturerSlotAvailable(int disciplineId, TeacherDisciplineRoleType requestedRole, int teacherId)
    {
        if (requestedRole != TeacherDisciplineRoleType.Lecturer)
        {
            return;
        }

        var lecturerExists = _teacherDisciplineRoleRepository.Query(r =>
                r.DisciplineId == disciplineId &&
                r.Role == TeacherDisciplineRoleType.Lecturer &&
                r.TeacherId != teacherId)
            .Any();

        if (lecturerExists)
        {
            throw new DomainException("Discipline already has an assigned lecturer.");
        }
    }

    private void EnsureNoDependentMarks(int teacherId, int disciplineId)
    {
        var hasDisciplineMarks = _studentDisciplineMarkRepository.Query(mark =>
            mark.TeacherId == teacherId &&
            mark.DisciplineId == disciplineId).Any();

        if (hasDisciplineMarks)
        {
            throw new DomainException("Cannot remove assignment while discipline marks reference this teacher.");
        }

        var classIds = _classSessionRepository.Query(c => c.DisciplineId == disciplineId)
            .Select(c => c.Id)
            .ToList();

        if (classIds.Count == 0)
        {
            return;
        }

        var hasClassMarks = _studentClassMarkRepository.Query(mark =>
                mark.TeacherId == teacherId &&
                classIds.Contains(mark.ClassId))
            .Any();

        if (hasClassMarks)
        {
            throw new DomainException("Cannot remove assignment while class marks reference this teacher.");
        }
    }

    private IReadOnlyCollection<int> ResolveDisciplineIds(DisciplineTeacherQuery query)
    {
        if (!query.IncludeCurriculumNeighbours)
        {
            return new[] { query.DisciplineId };
        }

        var disciplineNodes = _curriculumPlanRepository.Query(cp =>
                cp.Type == CurriculumPlanType.Discipline &&
                cp.DisciplineId.HasValue)
            .ToList();

        var matchingNodes = disciplineNodes
            .Where(cp => cp.DisciplineId == query.DisciplineId)
            .ToList();

        if (matchingNodes.Count == 0)
        {
            return new[] { query.DisciplineId };
        }

        var parentIds = matchingNodes
            .Where(cp => cp.ParentId.HasValue)
            .Select(cp => cp.ParentId!.Value)
            .Distinct()
            .ToList();

        if (parentIds.Count == 0)
        {
            return new[] { query.DisciplineId };
        }

        var relatedDisciplineIds = disciplineNodes
            .Where(cp => cp.ParentId.HasValue && parentIds.Contains(cp.ParentId.Value) && cp.DisciplineId.HasValue)
            .Select(cp => cp.DisciplineId!.Value)
            .ToList();

        var set = new HashSet<int>(relatedDisciplineIds);
        set.Add(query.DisciplineId);

        return set;
    }

    private static bool MatchesSearch(Teacher teacher, string loweredTerm)
    {
        return teacher.FirstName.ToLower().Contains(loweredTerm) ||
               teacher.LastName.ToLower().Contains(loweredTerm) ||
               teacher.MiddleName.ToLower().Contains(loweredTerm) ||
               teacher.Email.ToLower().Contains(loweredTerm) ||
               teacher.Phone.ToLower().Contains(loweredTerm);
    }

    private static string ComposeTeacherName(Teacher teacher) =>
        string.Join(" ", new[]
        {
            teacher.LastName,
            teacher.FirstName,
            teacher.MiddleName
        }.Where(part => !string.IsNullOrWhiteSpace(part)));
}

