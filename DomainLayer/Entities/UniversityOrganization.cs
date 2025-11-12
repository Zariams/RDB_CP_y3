using System.Collections.Generic;
using DomainLayer.ValueObjects;

namespace DomainLayer.Entities;

public class UniversityOrganization
{
    public int Id { get; set; }
    public int? ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public UniversityOrganizationType Type { get; set; } = UniversityOrganizationType.Faculty;

    public UniversityOrganization? Parent { get; set; }
    public ICollection<UniversityOrganization> Children { get; set; } = new List<UniversityOrganization>();
    public ICollection<Student> Students { get; set; } = new List<Student>();
    public ICollection<TeacherOccupation> TeacherOccupations { get; set; } = new List<TeacherOccupation>();
}

