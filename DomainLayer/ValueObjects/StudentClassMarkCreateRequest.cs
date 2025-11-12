using System;

namespace DomainLayer.ValueObjects;

public readonly record struct StudentClassMarkCreateRequest(
    int StudentId,
    int ClassId,
    byte MarkHundred,
    DateTime EvaluationDate,
    int TeacherId,
    byte? TryNumber = null,
    int? SubmissionId = null);

