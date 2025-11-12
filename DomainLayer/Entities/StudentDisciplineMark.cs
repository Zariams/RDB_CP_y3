using System;

namespace DomainLayer.Entities;

public class StudentDisciplineMark
{
    public int StudentId { get; set; }
    public int DisciplineId { get; set; }
    public byte MarkHundred { get; set; }
    public string MarkNational { get; set; } = string.Empty;
    public byte TryNumber { get; set; }
    public DateTime EvaluationDate { get; set; }
    public int TeacherId { get; set; }
    public byte[]? StudentInitials { get; set; }
    public bool? IsBestTry { get; set; }

    public Student? Student { get; set; }
    public Discipline? Discipline { get; set; }
    public Teacher? Teacher { get; set; }
}

