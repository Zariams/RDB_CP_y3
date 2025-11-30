using System;

namespace DomainLayer.ValueObjects;

public sealed record AdminClassMarkEntry(
    int StudentId,
    string StudentName,
    int ClassId,
    string ClassName,
    string DisciplineName,
    byte MarkHundred,
    byte TryNumber,
    DateTime EvaluationDate,
    int? TeacherId,
    string? TeacherName,
    bool IsBestTry);

public sealed record AdminDisciplineMarkEntry(
    int StudentId,
    string StudentName,
    int DisciplineId,
    string DisciplineName,
    byte MarkHundred,
    string MarkNational,
    byte TryNumber,
    DateTime EvaluationDate,
    int TeacherId,
    string? TeacherName,
    bool IsBestTry);

