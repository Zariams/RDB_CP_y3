using System;
using DomainLayer.ValueObjects;

namespace DomainLayer.ValueObjects;

public readonly record struct StudentDisciplineMarkUpdateRequest(
    int StudentId,
    int DisciplineId,
    byte TryNumber,
    byte MarkHundred,
    NationalMark MarkNational,
    DateTime EvaluationDate,
    int TeacherId);

