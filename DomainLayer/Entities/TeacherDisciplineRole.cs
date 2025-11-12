using DomainLayer.ValueObjects;

namespace DomainLayer.Entities;

public class TeacherDisciplineRole
{
    public int TeacherId { get; set; }
    public int DisciplineId { get; set; }
    public TeacherDisciplineRoleType Role { get; set; } = TeacherDisciplineRoleType.Lecturer;

    public Teacher? Teacher { get; set; }
    public Discipline? Discipline { get; set; }
}

