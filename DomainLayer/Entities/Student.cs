using System.Collections.Generic;
using DomainLayer.ValueObjects;

namespace DomainLayer.Entities;

public class Student
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public int GroupId { get; set; }
    public string? StudentTicketNumber { get; set; }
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

    public string GetFullName()
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(LastName))
        {
            parts.Add(LastName);
        }
        if (!string.IsNullOrWhiteSpace(FirstName))
        {
            parts.Add(FirstName);
        }
        if (!string.IsNullOrWhiteSpace(MiddleName))
        {
            parts.Add(MiddleName);
        }

        return string.Join(" ", parts);
    }
}
