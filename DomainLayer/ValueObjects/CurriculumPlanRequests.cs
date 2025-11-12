using System.Collections.Generic;

namespace DomainLayer.ValueObjects;

public sealed record CurriculumPlanCreateRequest(
    string Name,
    CurriculumPlanType Type,
    int? ParentId,
    int? SpecialityId,
    int? DisciplineId,
    int? EnrollYear,
    int? PlannedHours);

public sealed record CurriculumPlanUpdateRequest(
    string Name,
    int? DisciplineId,
    int? SpecialityId,
    int? PlannedHours);

public sealed record CurriculumPlanNode(
    int Id,
    string Name,
    CurriculumPlanType Type,
    int? SpecialityId,
    int? DisciplineId,
    int? EnrollYear,
    int? PlannedHours,
    IReadOnlyList<CurriculumPlanNode> Children);


