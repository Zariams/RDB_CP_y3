using System.Collections.Generic;
using DomainLayer.ValueObjects;

namespace DomainLayer.Entities;

public class CurriculumPlan
{
    public int Id { get; set; }
    public int? ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public CurriculumPlanType Type { get; set; } = CurriculumPlanType.IntakeYear;
    public int? SpecialityId { get; set; }
    public int? PlannedHours { get; set; }
    public int? DisciplineId { get; set; }
    public int? EnrollYear { get; set; }

    public CurriculumPlan? Parent { get; set; }
    public ICollection<CurriculumPlan> Children { get; set; } = new List<CurriculumPlan>();
    public UniversityOrganization? Speciality { get; set; }
    public Discipline? Discipline { get; set; }
}

