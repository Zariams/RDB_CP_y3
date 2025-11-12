using System;

namespace DomainLayer.ValueObjects;

public readonly record struct TeacherOccupationAssignRequest(
    int TeacherId,
    int OrganizationId,
    TeacherOccupationType OccupationType,
    DateTime StartDate,
    DateTime? EndDate);

