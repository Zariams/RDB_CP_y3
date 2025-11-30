using System;

namespace DomainLayer.ValueObjects;

public sealed record MarkHistoryEntry(
    long LogId,
    int StudentId,
    string StudentName,
    int? ClassId,
    string? ClassName,
    int? DisciplineId,
    string? DisciplineName,
    string OperationType,
    byte? OldMarkHundred,
    byte? NewMarkHundred,
    string? OldMarkNational,
    string? NewMarkNational,
    DateTime? OldEvaluationDate,
    DateTime? NewEvaluationDate,
    DateTime ModifiedTime,
    int? ModifierTeacherId,
    string? ModifierTeacherName);

