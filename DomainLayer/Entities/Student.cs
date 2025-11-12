using System.Collections.Generic;
using DomainLayer.ValueObjects;

namespace DomainLayer.Entities;

public class Student
{
    public int Id { get; set; }
    public byte[]? FirstName { get; set; }
    public byte[]? LastName { get; set; }
    public byte[]? MiddleName { get; set; }
    public byte[]? PhoneNumber { get; set; }
    public byte[]? Email { get; set; }
    public int GroupId { get; set; }
    public byte[]? StudentTicketNumber { get; set; }
    public int EnrollYear { get; set; }
    public double? AverageScore { get; set; }
    public byte? ScoreCount { get; set; }
    public int? SpecialityId { get; set; }
    public Gender? Gender { get; set; }

    public UniversityOrganization? Group { get; set; }
    public UniversityOrganization? Speciality { get; set; }
    public ICollection<StudentClassMark> ClassMarks { get; set; } = new List<StudentClassMark>();
    public ICollection<StudentDisciplineMark> DisciplineMarks { get; set; } = new List<StudentDisciplineMark>();
    public ICollection<StudentSubmission> Submissions { get; set; } = new List<StudentSubmission>();
}
