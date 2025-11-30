using System.Linq;
using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using Microsoft.Extensions.Logging;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminMarksService : IAdminMarksService
{
    private readonly IUnitOfWork _uow;
    private readonly IStudentAssessmentService _assessmentService;
    private readonly IAdminMarksQueryService _marksQueryService;
    private readonly IMarkHistoryService _markHistoryService;
    private readonly ILogger<AdminMarksService> _logger;

    public AdminMarksService(
        IUnitOfWork uow,
        IStudentAssessmentService assessmentService,
        IAdminMarksQueryService marksQueryService,
        IMarkHistoryService markHistoryService,
        ILogger<AdminMarksService> logger)
    {
        _uow = uow;
        _assessmentService = assessmentService;
        _marksQueryService = marksQueryService;
        _markHistoryService = markHistoryService;
        _logger = logger;
    }

    public async Task<int> RecordOrUpdateClassMarkAsync(AdminRecordClassMarkCommand command, CancellationToken ct = default)
    {
        var marks = await _assessmentService.GetClassMarksByClassAsync(command.StudentId, command.ClassId, ct);
        var existing = marks.FirstOrDefault(m => m.TryNumber == command.TryNumber);

        if (existing != null)
        {
            var updateRequest = new StudentClassMarkUpdateRequest(
                command.StudentId,
                command.ClassId,
                command.TryNumber,
                command.MarkHundred,
                command.EvaluationDate,
                command.TeacherId ?? 0);

            await _assessmentService.UpdateClassMarkAsync(updateRequest, ct);
            await _uow.SaveChangesAsync(ct);

            _logger.LogInformation("Updated class mark for student {StudentId}, class {ClassId}, try {TryNumber}", command.StudentId, command.ClassId, command.TryNumber);
            return command.StudentId;
        }
        else
        {
            var createRequest = new StudentClassMarkCreateRequest(
                command.StudentId,
                command.ClassId,
                command.MarkHundred,
                command.EvaluationDate,
                command.TeacherId ?? 0,
                command.TryNumber);

            await _assessmentService.RecordClassMarkAsync(createRequest, ct);
            await _uow.SaveChangesAsync(ct);

            _logger.LogInformation("Recorded class mark for student {StudentId}, class {ClassId}, try {TryNumber}", command.StudentId, command.ClassId, command.TryNumber);
            return command.StudentId;
        }
    }

    public async Task RemoveClassMarkAsync(int studentId, int classId, byte tryNumber, CancellationToken ct = default)
    {
        var key = new StudentClassMarkKey(studentId, classId, tryNumber);
        await _assessmentService.RemoveClassMarkAsync(key, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Removed class mark for student {StudentId}, class {ClassId}, try {TryNumber}", studentId, classId, tryNumber);
    }

    public async Task<int> RecordOrUpdateDisciplineMarkAsync(AdminRecordDisciplineMarkCommand command, CancellationToken ct = default)
    {
        var marks = await _assessmentService.GetDisciplineMarksByDisciplineAsync(command.StudentId, command.DisciplineId, ct);
        var existing = marks.FirstOrDefault(m => m.TryNumber == command.TryNumber);

        if (existing != null)
        {
            var updateRequest = new StudentDisciplineMarkUpdateRequest(
                command.StudentId,
                command.DisciplineId,
                command.TryNumber,
                command.MarkHundred,
                NationalMark.From(command.MarkNational),
                command.EvaluationDate,
                command.TeacherId);

            await _assessmentService.UpdateDisciplineMarkAsync(updateRequest, ct);
            await _uow.SaveChangesAsync(ct);

            _logger.LogInformation("Updated discipline mark for student {StudentId}, discipline {DisciplineId}, try {TryNumber}", command.StudentId, command.DisciplineId, command.TryNumber);
            return command.StudentId;
        }
        else
        {
            var createRequest = new StudentDisciplineMarkCreateRequest(
                command.StudentId,
                command.DisciplineId,
                command.MarkHundred,
                NationalMark.From(command.MarkNational),
                command.EvaluationDate,
                command.TeacherId,
                command.TryNumber);

            await _assessmentService.RecordDisciplineMarkAsync(createRequest, ct);
            await _uow.SaveChangesAsync(ct);

            _logger.LogInformation("Recorded discipline mark for student {StudentId}, discipline {DisciplineId}, try {TryNumber}", command.StudentId, command.DisciplineId, command.TryNumber);
            return command.StudentId;
        }
    }

    public async Task RemoveDisciplineMarkAsync(int studentId, int disciplineId, byte tryNumber, CancellationToken ct = default)
    {
        var key = new StudentDisciplineMarkKey(studentId, disciplineId, tryNumber);
        await _assessmentService.RemoveDisciplineMarkAsync(key, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Removed discipline mark for student {StudentId}, discipline {DisciplineId}, try {TryNumber}", studentId, disciplineId, tryNumber);
    }

    public async Task<PagedResult<ClassMarkDto>> GetClassMarksAsync(MarkQuery? query, CancellationToken ct = default)
    {
        query ??= new MarkQuery(null, null, null, null, null);

        var allMarks = await _marksQueryService.GetClassMarksAsync(
            query.StudentId,
            query.ClassId,
            query.FromDate,
            query.ToDate,
            ct);

        var totalCount = allMarks.Count;
        var pagedMarks = allMarks
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        var dtos = pagedMarks.Select(m => new ClassMarkDto(
            m.StudentId,
            m.StudentName,
            m.ClassId,
            m.ClassName,
            m.DisciplineName,
            m.MarkHundred,
            m.TryNumber,
            m.EvaluationDate,
            m.TeacherId,
            m.TeacherName,
            m.IsBestTry
        )).ToList();

        _logger.LogInformation("Retrieved {Count} class marks (page {Page}, total {Total})", dtos.Count, query.Page, totalCount);
        return new PagedResult<ClassMarkDto>(dtos, totalCount, query.Page, query.PageSize);
    }

    public async Task<PagedResult<DisciplineMarkDto>> GetDisciplineMarksAsync(MarkQuery? query, CancellationToken ct = default)
    {
        query ??= new MarkQuery(null, null, null, null, null);

        var allMarks = await _marksQueryService.GetDisciplineMarksAsync(
            query.StudentId,
            query.DisciplineId,
            query.FromDate,
            query.ToDate,
            ct);

        var totalCount = allMarks.Count;
        var pagedMarks = allMarks
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        var dtos = pagedMarks.Select(m => new DisciplineMarkDto(
            m.StudentId,
            m.StudentName,
            m.DisciplineId,
            m.DisciplineName,
            m.MarkHundred,
            m.MarkNational,
            m.TryNumber,
            m.EvaluationDate,
            m.TeacherId,
            m.TeacherName,
            m.IsBestTry
        )).ToList();

        _logger.LogInformation("Retrieved {Count} discipline marks (page {Page}, total {Total})", dtos.Count, query.Page, totalCount);
        return new PagedResult<DisciplineMarkDto>(dtos, totalCount, query.Page, query.PageSize);
    }

    public async Task<IReadOnlyList<MarkLogEntryDto>> GetMarkHistoryAsync(int studentId, int? classId, int? disciplineId, CancellationToken ct = default)
    {
        var classLogs = new List<MarkLogEntryDto>();
        var disciplineLogs = new List<MarkLogEntryDto>();

        if (classId == null || classId.Value > 0)
        {
            var classHistory = await _markHistoryService.GetClassMarkHistoryAsync(studentId, classId, ct);
            classLogs = classHistory.Select(h => new MarkLogEntryDto(
                (int)h.LogId,
                h.StudentId,
                h.StudentName,
                h.ClassId,
                h.ClassName,
                h.DisciplineId,
                h.DisciplineName,
                h.OperationType,
                h.OldMarkHundred,
                h.NewMarkHundred,
                null,
                null,
                h.OldEvaluationDate,
                h.NewEvaluationDate,
                h.ModifiedTime,
                h.ModifierTeacherId,
                h.ModifierTeacherName
            )).ToList();
        }

        if (disciplineId == null || disciplineId.Value > 0)
        {
            var disciplineHistory = await _markHistoryService.GetDisciplineMarkHistoryAsync(studentId, disciplineId, ct);
            disciplineLogs = disciplineHistory.Select(h => new MarkLogEntryDto(
                (int)h.LogId,
                h.StudentId,
                h.StudentName,
                h.ClassId,
                h.ClassName,
                h.DisciplineId,
                h.DisciplineName,
                h.OperationType,
                h.OldMarkHundred,
                h.NewMarkHundred,
                h.OldMarkNational,
                h.NewMarkNational,
                h.OldEvaluationDate,
                h.NewEvaluationDate,
                h.ModifiedTime,
                h.ModifierTeacherId,
                h.ModifierTeacherName
            )).ToList();
        }

        var allLogs = classLogs.Concat(disciplineLogs)
            .OrderByDescending(l => l.ModifiedTime)
            .ToList();

        _logger.LogInformation("Retrieved {Count} mark history entries for student {StudentId}", allLogs.Count, studentId);
        return allLogs;
    }
}
