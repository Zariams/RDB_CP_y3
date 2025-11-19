using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Entities;
using DomainLayer.Events;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Repositories;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using Microsoft.Extensions.Logging;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminMarksService : IAdminMarksService
{
    private readonly IUnitOfWork _uow;
    private readonly IDomainEventDispatcher _eventDispatcher;
    private readonly IStudentClassMarkRepository _classMarkRepository;
    private readonly IStudentDisciplineMarkRepository _disciplineMarkRepository;
    private readonly ILogger<AdminMarksService> _logger;

    public AdminMarksService(
        IUnitOfWork uow,
        IDomainEventDispatcher eventDispatcher,
        IStudentClassMarkRepository classMarkRepository,
        IStudentDisciplineMarkRepository disciplineMarkRepository,
        ILogger<AdminMarksService> logger)
    {
        _uow = uow;
        _eventDispatcher = eventDispatcher;
        _classMarkRepository = classMarkRepository;
        _disciplineMarkRepository = disciplineMarkRepository;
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
}

