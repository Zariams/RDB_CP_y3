using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using InfrastructureLayer.Persistence.DbContexts;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureLayer.Services;

public class MarkHistoryService : IMarkHistoryService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IStudentRepository _studentRepository;
    private readonly IClassSessionRepository _classSessionRepository;
    private readonly IDisciplineRepository _disciplineRepository;
    private readonly ITeacherRepository _teacherRepository;

    public MarkHistoryService(
        ApplicationDbContext dbContext,
        IStudentRepository studentRepository,
        IClassSessionRepository classSessionRepository,
        IDisciplineRepository disciplineRepository,
        ITeacherRepository teacherRepository)
    {
        _dbContext = dbContext;
        _studentRepository = studentRepository;
        _classSessionRepository = classSessionRepository;
        _disciplineRepository = disciplineRepository;
        _teacherRepository = teacherRepository;
    }

    public async Task<IReadOnlyList<MarkHistoryEntry>> GetClassMarkHistoryAsync(int studentId, int? classId, CancellationToken cancellationToken = default)
    {
        // Load student separately to avoid encrypted field issues
        var student = await _studentRepository.GetByIdAsync(studentId, cancellationToken);
        var studentName = student != null 
            ? $"{student.LastName} {student.FirstName} {student.MiddleName}".Trim()
            : $"Student {studentId}";

        var query = _dbContext.StudentClassMarkLogs
            .Include(l => l.Class)
                .ThenInclude(c => c.Topic)
                    .ThenInclude(t => t.Discipline)
            .Where(l => l.StudentId == studentId);

        if (classId.HasValue && classId.Value > 0)
        {
            query = query.Where(l => l.ClassId == classId.Value);
        }

        var logs = await query
            .OrderByDescending(l => l.ModifiedTime)
            .ToListAsync(cancellationToken);

        // Load teachers separately
        var teacherIds = logs
            .Where(l => l.ModifierTeacherId.HasValue)
            .Select(l => l.ModifierTeacherId!.Value)
            .Distinct()
            .ToList();

        var teachers = teacherIds.Count > 0
            ? await _teacherRepository.ListAsync(t => teacherIds.Contains(t.Id), cancellationToken)
            : Array.Empty<Teacher>();

        var teacherDict = teachers.ToDictionary(t => t.Id, t => $"{t.LastName} {t.FirstName}".Trim());

        return logs.Select(l => new MarkHistoryEntry(
            (int)l.LogId,
            l.StudentId,
            studentName,
            l.ClassId,
            l.Class?.Name,
            l.Class?.Topic?.Discipline?.Id,
            l.Class?.Topic?.Discipline?.Name,
            l.OperationType,
            l.OldMarkHundred,
            l.NewMarkHundred,
            null,
            null,
            l.OldEvaluationDate,
            l.NewEvaluationDate,
            l.ModifiedTime,
            l.ModifierTeacherId,
            l.ModifierTeacherId.HasValue && teacherDict.TryGetValue(l.ModifierTeacherId.Value, out var teacherName) ? teacherName : null
        )).ToList();
    }

    public async Task<IReadOnlyList<MarkHistoryEntry>> GetDisciplineMarkHistoryAsync(int studentId, int? disciplineId, CancellationToken cancellationToken = default)
    {
        // Load student separately to avoid encrypted field issues
        var student = await _studentRepository.GetByIdAsync(studentId, cancellationToken);
        var studentName = student != null 
            ? $"{student.LastName} {student.FirstName} {student.MiddleName}".Trim()
            : $"Student {studentId}";

        var query = _dbContext.StudentDisciplineMarkLogs
            .Include(l => l.Discipline)
            .Where(l => l.StudentId == studentId);

        if (disciplineId.HasValue && disciplineId.Value > 0)
        {
            query = query.Where(l => l.DisciplineId == disciplineId.Value);
        }

        var logs = await query
            .OrderByDescending(l => l.ModifiedTime)
            .ToListAsync(cancellationToken);

        // Load teachers separately
        var teacherIds = logs
            .Where(l => l.ModifierTeacherId.HasValue)
            .Select(l => l.ModifierTeacherId!.Value)
            .Distinct()
            .ToList();

        var teachers = teacherIds.Count > 0
            ? await _teacherRepository.ListAsync(t => teacherIds.Contains(t.Id), cancellationToken)
            : Array.Empty<Teacher>();

        var teacherDict = teachers.ToDictionary(t => t.Id, t => $"{t.LastName} {t.FirstName}".Trim());

        return logs.Select(l => new MarkHistoryEntry(
            (int)l.LogId,
            l.StudentId,
            studentName,
            null,
            null,
            l.DisciplineId,
            l.Discipline?.Name,
            l.OperationType,
            l.OldMarkHundred,
            l.NewMarkHundred,
            l.OldMarkNational,
            l.NewMarkNational,
            l.OldEvaluationDate,
            l.NewEvaluationDate,
            l.ModifiedTime,
            l.ModifierTeacherId,
            l.ModifierTeacherId.HasValue && teacherDict.TryGetValue(l.ModifierTeacherId.Value, out var teacherName) ? teacherName : null
        )).ToList();
    }
}

