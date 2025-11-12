using System.Collections.Generic;

namespace DomainLayer.Entities;

public class Discipline
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ControlTypeId { get; set; } = string.Empty;

    public ICollection<Topic> Topics { get; set; } = new List<Topic>();
    public ICollection<CurriculumPlan> CurriculumPlans { get; set; } = new List<CurriculumPlan>();
    public ICollection<TeacherDisciplineRole> TeacherRoles { get; set; } = new List<TeacherDisciplineRole>();
    public ICollection<StudentDisciplineMark> StudentDisciplineMarks { get; set; } = new List<StudentDisciplineMark>();
}

