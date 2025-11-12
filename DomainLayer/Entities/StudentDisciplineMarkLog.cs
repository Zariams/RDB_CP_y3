using System;

namespace DomainLayer.Entities;

public class StudentDisciplineMarkLog
{
    public long LogId { get; set; }
    public int StudentId { get; set; }
    public int DisciplineId { get; set; }
    public byte TryNumber { get; set; }
    public string OperationType { get; set; } = string.Empty;
    public byte? OldMarkHundred { get; set; }
    public byte? NewMarkHundred { get; set; }
    public string? OldMarkNational { get; set; }
    public string? NewMarkNational { get; set; }
    public DateTime? OldEvaluationDate { get; set; }
    public DateTime? NewEvaluationDate { get; set; }
    public DateTime ModifiedTime { get; set; }
    public int? ModifierTeacherId { get; set; }

    public Student? Student { get; set; }
    public Discipline? Discipline { get; set; }
    public Teacher? ModifierTeacher { get; set; }
}

