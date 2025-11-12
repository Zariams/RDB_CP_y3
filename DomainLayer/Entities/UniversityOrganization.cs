using System.Collections.Generic;

namespace DomainLayer.Entities;

public class UniversityOrganization
{
    public int Id { get; set; }
    public int? ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TypeId { get; set; } = string.Empty;

    public UniversityOrganization? Parent { get; set; }
    public ICollection<UniversityOrganization> Children { get; set; } = new List<UniversityOrganization>();
    public ICollection<Student> Students { get; set; } = new List<Student>();
    public ICollection<TeacherOccupation> TeacherOccupations { get; set; } = new List<TeacherOccupation>();
}

