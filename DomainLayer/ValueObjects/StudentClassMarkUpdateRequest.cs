using System;

namespace DomainLayer.ValueObjects;

public readonly record struct StudentClassMarkUpdateRequest(
    int StudentId,
    int ClassId,
    byte TryNumber,
    byte MarkHundred,
    DateTime EvaluationDate,
    int TeacherId,
    int? SubmissionId = null);

