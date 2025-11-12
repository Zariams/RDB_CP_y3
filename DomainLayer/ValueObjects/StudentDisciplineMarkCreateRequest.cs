using System;
using DomainLayer.ValueObjects;

namespace DomainLayer.ValueObjects;

public readonly record struct StudentDisciplineMarkCreateRequest(
    int StudentId,
    int DisciplineId,
    byte MarkHundred,
    NationalMark MarkNational,
    DateTime EvaluationDate,
    int TeacherId,
    byte? TryNumber = null);

