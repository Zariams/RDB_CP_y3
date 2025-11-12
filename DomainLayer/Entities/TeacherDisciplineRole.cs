namespace DomainLayer.Entities;

public class TeacherDisciplineRole
{
    public int TeacherId { get; set; }
    public int DisciplineId { get; set; }
    public string DisciplineRoleId { get; set; } = string.Empty;

    public Teacher? Teacher { get; set; }
    public Discipline? Discipline { get; set; }
}

