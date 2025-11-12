using System;

namespace DomainLayer.ValueObjects;

public readonly record struct TeacherOccupationSummary(
    int TeacherId,
    string TeacherName,
    int OrganizationId,
    string OrganizationName,
    string OrganizationPath,
    TeacherOccupationType OccupationType,
    DateTime? StartDate,
    DateTime? EndDate);

