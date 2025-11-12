using System.Collections.Generic;

namespace DomainLayer.Entities;

public class Teacher
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public ICollection<TeacherDisciplineRole> DisciplineRoles { get; set; } = new List<TeacherDisciplineRole>();
    public ICollection<TeacherOccupation> Occupations { get; set; } = new List<TeacherOccupation>();
    public ICollection<StudentClassMark> StudentClassMarks { get; set; } = new List<StudentClassMark>();
    public ICollection<StudentDisciplineMark> StudentDisciplineMarks { get; set; } = new List<StudentDisciplineMark>();
}

