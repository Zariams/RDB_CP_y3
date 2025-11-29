using System.Linq;
using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Entities;
using DomainLayer.Events;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Repositories;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using InfrastructureLayer.Persistence.DbContexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminMarksService : IAdminMarksService
{
    private readonly IUnitOfWork _uow;
    private readonly IDomainEventDispatcher _eventDispatcher;
    private readonly IStudentClassMarkRepository _classMarkRepository;
    private readonly IStudentDisciplineMarkRepository _disciplineMarkRepository;
    private readonly ApplicationDbContext _dbContext;
    private readonly IStudentDirectoryService _studentDirectoryService;
    private readonly ILogger<AdminMarksService> _logger;

    public AdminMarksService(
        IUnitOfWork uow,
        IDomainEventDispatcher eventDispatcher,
        IStudentClassMarkRepository classMarkRepository,
        IStudentDisciplineMarkRepository disciplineMarkRepository,
        ApplicationDbContext dbContext,
        IStudentDirectoryService studentDirectoryService,
        ILogger<AdminMarksService> logger)
    {
        _uow = uow;
        _eventDispatcher = eventDispatcher;
        _classMarkRepository = classMarkRepository;
        _disciplineMarkRepository = disciplineMarkRepository;
        _dbContext = dbContext;
        _studentDirectoryService = studentDirectoryService;
        _logger = logger;
    }

    public async Task<int> RecordOrUpdateClassMarkAsync(AdminRecordClassMarkCommand command, CancellationToken ct = default)
    {
        var existing = await _classMarkRepository.GetAsync(command.StudentId, command.ClassId, command.TryNumber, ct);

        if (existing != null)
        {
            existing.MarkHundred = command.MarkHundred;
            existing.EvaluationDate = command.EvaluationDate;
            existing.TeacherId = command.TeacherId;

            await _uow.StudentClassMarks.UpdateAsync(existing, ct);
            await _uow.SaveChangesAsync(ct);

            await _eventDispatcher.DispatchAsync(
                new StudentClassMarkUpdatedEvent(existing, DateTime.UtcNow), ct);

            _logger.LogInformation("Updated class mark for student {StudentId}, class {ClassId}, try {TryNumber}", command.StudentId, command.ClassId, command.TryNumber);
            return existing.StudentId;
        }
        else
        {
            var mark = new StudentClassMark
            {
                StudentId = command.StudentId,
                ClassId = command.ClassId,
                MarkHundred = command.MarkHundred,
                TryNumber = command.TryNumber,
                EvaluationDate = command.EvaluationDate,
                TeacherId = command.TeacherId
            };

            await _uow.StudentClassMarks.AddAsync(mark, ct);
            await _uow.SaveChangesAsync(ct);

            await _eventDispatcher.DispatchAsync(
                new StudentClassMarkRecordedEvent(mark, DateTime.UtcNow), ct);

            _logger.LogInformation("Recorded class mark for student {StudentId}, class {ClassId}, try {TryNumber}", command.StudentId, command.ClassId, command.TryNumber);
            return mark.StudentId;
        }
    }

    public async Task RemoveClassMarkAsync(int studentId, int classId, byte tryNumber, CancellationToken ct = default)
    {
        var mark = await _classMarkRepository.GetAsync(studentId, classId, tryNumber, ct);
        if (mark == null)
            throw new InvalidOperationException($"Class mark not found.");

        await _uow.StudentClassMarks.RemoveAsync(mark, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new StudentClassMarkRemovedEvent(studentId, classId, tryNumber, DateTime.UtcNow), ct);

        _logger.LogInformation("Removed class mark for student {StudentId}, class {ClassId}, try {TryNumber}", studentId, classId, tryNumber);
    }

    public async Task<int> RecordOrUpdateDisciplineMarkAsync(AdminRecordDisciplineMarkCommand command, CancellationToken ct = default)
    {
        var existing = await _disciplineMarkRepository.GetAsync(command.StudentId, command.DisciplineId, command.TryNumber, ct);

        if (existing != null)
        {
            existing.MarkHundred = command.MarkHundred;
            existing.MarkNational = NationalMark.From(command.MarkNational);
            existing.EvaluationDate = command.EvaluationDate;
            existing.TeacherId = command.TeacherId;

            await _uow.StudentDisciplineMarks.UpdateAsync(existing, ct);
            await _uow.SaveChangesAsync(ct);

            await _eventDispatcher.DispatchAsync(
                new StudentDisciplineMarkUpdatedEvent(existing, DateTime.UtcNow), ct);

            _logger.LogInformation("Updated discipline mark for student {StudentId}, discipline {DisciplineId}, try {TryNumber}", command.StudentId, command.DisciplineId, command.TryNumber);
            return existing.StudentId;
        }
        else
        {
            var mark = new StudentDisciplineMark
            {
                StudentId = command.StudentId,
                DisciplineId = command.DisciplineId,
                MarkHundred = command.MarkHundred,
                MarkNational = NationalMark.From(command.MarkNational),
                TryNumber = command.TryNumber,
                EvaluationDate = command.EvaluationDate,
                TeacherId = command.TeacherId
            };

            await _uow.StudentDisciplineMarks.AddAsync(mark, ct);
            await _uow.SaveChangesAsync(ct);

            await _eventDispatcher.DispatchAsync(
                new StudentDisciplineMarkRecordedEvent(mark, DateTime.UtcNow), ct);

            _logger.LogInformation("Recorded discipline mark for student {StudentId}, discipline {DisciplineId}, try {TryNumber}", command.StudentId, command.DisciplineId, command.TryNumber);
            return mark.StudentId;
        }
    }

    public async Task RemoveDisciplineMarkAsync(int studentId, int disciplineId, byte tryNumber, CancellationToken ct = default)
    {
        var mark = await _disciplineMarkRepository.GetAsync(studentId, disciplineId, tryNumber, ct);
        if (mark == null)
            throw new InvalidOperationException($"Discipline mark not found.");

        await _uow.StudentDisciplineMarks.RemoveAsync(mark, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new StudentDisciplineMarkRemovedEvent(studentId, disciplineId, tryNumber, DateTime.UtcNow), ct);

        _logger.LogInformation("Removed discipline mark for student {StudentId}, discipline {DisciplineId}, try {TryNumber}", studentId, disciplineId, tryNumber);
    }

    public async Task<PagedResult<ClassMarkDto>> GetClassMarksAsync(MarkQuery? query, CancellationToken ct = default)
    {
        query ??= new MarkQuery(null, null, null, null, null);

        var queryable = _uow.StudentClassMarks.Query()
            .Include(m => m.Class)
                .ThenInclude(c => c.Topic)
                    .ThenInclude(t => t.Discipline)
            .Include(m => m.Teacher)
            .AsQueryable();

        if (query.StudentId.HasValue)
        {
            queryable = queryable.Where(m => m.StudentId == query.StudentId.Value);
        }

        if (query.ClassId.HasValue)
        {
            queryable = queryable.Where(m => m.ClassId == query.ClassId.Value);
        }

        if (query.FromDate.HasValue)
        {
            queryable = queryable.Where(m => m.EvaluationDate >= query.FromDate.Value);
        }

        if (query.ToDate.HasValue)
        {
            queryable = queryable.Where(m => m.EvaluationDate <= query.ToDate.Value);
        }

        var totalCount = await queryable.CountAsync(ct);
        var marks = await queryable
            .OrderByDescending(m => m.EvaluationDate)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        // Load students separately using ListAsync to avoid encrypted field issues
        var studentIds = marks.Select(m => m.StudentId).Distinct().ToList();
        var allStudents = await _uow.Students.ListAsync(ct);
        var studentDict = allStudents
            .Where(s => studentIds.Contains(s.Id))
            .ToDictionary(s => s.Id, s => s);

        var dtos = marks.Select(m =>
        {
            var student = studentDict.GetValueOrDefault(m.StudentId);
            var studentName = student != null ? student.GetFullName() : $"Student {m.StudentId}";

            return new ClassMarkDto(
                m.StudentId,
                studentName,
                m.ClassId,
                m.Class.Name,
                m.Class.Topic?.Discipline?.Name ?? string.Empty,
                m.MarkHundred,
                m.TryNumber,
                m.EvaluationDate,
                m.TeacherId,
                m.Teacher != null ? $"{m.Teacher.LastName} {m.Teacher.FirstName}" : null,
                m.IsBestTry ?? false
            );
        }).ToList();

        _logger.LogInformation("Retrieved {Count} class marks (page {Page}, total {Total})", dtos.Count, query.Page, totalCount);
        return new PagedResult<ClassMarkDto>(dtos, totalCount, query.Page, query.PageSize);
    }

    public async Task<PagedResult<DisciplineMarkDto>> GetDisciplineMarksAsync(MarkQuery? query, CancellationToken ct = default)
    {
        query ??= new MarkQuery(null, null, null, null, null);

        var queryable = _uow.StudentDisciplineMarks.Query()
            .Include(m => m.Discipline)
            .Include(m => m.Teacher)
            .AsQueryable();

        if (query.StudentId.HasValue)
        {
            queryable = queryable.Where(m => m.StudentId == query.StudentId.Value);
        }

        if (query.DisciplineId.HasValue)
        {
            queryable = queryable.Where(m => m.DisciplineId == query.DisciplineId.Value);
        }

        if (query.FromDate.HasValue)
        {
            queryable = queryable.Where(m => m.EvaluationDate >= query.FromDate.Value);
        }

        if (query.ToDate.HasValue)
        {
            queryable = queryable.Where(m => m.EvaluationDate <= query.ToDate.Value);
        }

        var totalCount = await queryable.CountAsync(ct);
        var marks = await queryable
            .OrderByDescending(m => m.EvaluationDate)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        // Load students separately using ListAsync to avoid encrypted field issues
        var studentIds = marks.Select(m => m.StudentId).Distinct().ToList();
        var allStudents = await _uow.Students.ListAsync(ct);
        var studentDict = allStudents
            .Where(s => studentIds.Contains(s.Id))
            .ToDictionary(s => s.Id, s => s);

        var dtos = marks.Select(m =>
        {
            var student = studentDict.GetValueOrDefault(m.StudentId);
            var studentName = student != null ? student.GetFullName() : $"Student {m.StudentId}";

            return new DisciplineMarkDto(
                m.StudentId,
                studentName,
                m.DisciplineId,
                m.Discipline.Name,
                m.MarkHundred,
                m.MarkNational.ToString(),
                m.TryNumber,
                m.EvaluationDate,
                m.TeacherId,
                m.Teacher != null ? $"{m.Teacher.LastName} {m.Teacher.FirstName}" : null,
                m.IsBestTry ?? false
            );
        }).ToList();

        _logger.LogInformation("Retrieved {Count} discipline marks (page {Page}, total {Total})", dtos.Count, query.Page, totalCount);
        return new PagedResult<DisciplineMarkDto>(dtos, totalCount, query.Page, query.PageSize);
    }

    public async Task<IReadOnlyList<MarkLogEntryDto>> GetMarkHistoryAsync(int studentId, int? classId, int? disciplineId, CancellationToken ct = default)
    {
        var classLogs = new List<MarkLogEntryDto>();
        var disciplineLogs = new List<MarkLogEntryDto>();

        // Load student separately to avoid encrypted field issues
        var studentProfile = await _studentDirectoryService.GetStudentProfileAsync(studentId, ct);
        var studentName = studentProfile != null 
            ? $"{studentProfile.LastName} {studentProfile.FirstName} {studentProfile.MiddleName}".Trim()
            : $"Student {studentId}";

        if (classId == null || classId.Value > 0)
        {
            var classLogQuery = _dbContext.StudentClassMarkLogs
                .Include(l => l.Class)
                    .ThenInclude(c => c.Topic)
                        .ThenInclude(t => t.Discipline)
                .Where(l => l.StudentId == studentId);

            if (classId.HasValue && classId.Value > 0)
            {
                classLogQuery = classLogQuery.Where(l => l.ClassId == classId.Value);
            }

            var classLogEntries = await classLogQuery
                .OrderByDescending(l => l.ModifiedTime)
                .ToListAsync(ct);

            classLogs = classLogEntries.Select(l => new MarkLogEntryDto(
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
                null // Teacher name would require additional query
            )).ToList();
        }

        if (disciplineId == null || disciplineId.Value > 0)
        {
            var disciplineLogQuery = _dbContext.StudentDisciplineMarkLogs
                .Include(l => l.Discipline)
                .Where(l => l.StudentId == studentId);

            if (disciplineId.HasValue && disciplineId.Value > 0)
            {
                disciplineLogQuery = disciplineLogQuery.Where(l => l.DisciplineId == disciplineId.Value);
            }

            var disciplineLogEntries = await disciplineLogQuery
                .OrderByDescending(l => l.ModifiedTime)
                .ToListAsync(ct);

            disciplineLogs = disciplineLogEntries.Select(l => new MarkLogEntryDto(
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
                null // Teacher name would require additional query
            )).ToList();
        }

        var allLogs = classLogs.Concat(disciplineLogs)
            .OrderByDescending(l => l.ModifiedTime)
            .ToList();

        _logger.LogInformation("Retrieved {Count} mark history entries for student {StudentId}", allLogs.Count, studentId);
        return allLogs;
    }
}

