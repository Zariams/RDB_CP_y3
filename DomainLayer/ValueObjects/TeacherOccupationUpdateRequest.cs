using System;

namespace DomainLayer.ValueObjects;

public readonly record struct TeacherOccupationUpdateRequest(
    TeacherOccupationType OccupationType,
    DateTime StartDate,
    DateTime? EndDate);

