using System.Collections.Generic;

namespace DomainLayer.Entities;

public class CurriculumPlan
{
    public int Id { get; set; }
    public int? ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TypeId { get; set; } = string.Empty;
    public int? SpecialityId { get; set; }
    public int? PlannedHours { get; set; }
    public int? DisciplineId { get; set; }
    public int? EnrollYear { get; set; }

    public CurriculumPlan? Parent { get; set; }
    public ICollection<CurriculumPlan> Children { get; set; } = new List<CurriculumPlan>();
    public UniversityOrganization? Speciality { get; set; }
    public Discipline? Discipline { get; set; }
}

