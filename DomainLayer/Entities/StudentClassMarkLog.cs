using System;

namespace DomainLayer.Entities;

public class StudentClassMarkLog
{
    public long LogId { get; set; }
    public int StudentId { get; set; }
    public int ClassId { get; set; }
    public byte TryNumber { get; set; }
    public string OperationType { get; set; } = string.Empty;
    public byte? OldMarkHundred { get; set; }
    public byte? NewMarkHundred { get; set; }
    public DateTime? OldEvaluationDate { get; set; }
    public DateTime? NewEvaluationDate { get; set; }
    public DateTime ModifiedTime { get; set; }
    public int? ModifierTeacherId { get; set; }

    public Student? Student { get; set; }
    public ClassSession? Class { get; set; }
    public Teacher? ModifierTeacher { get; set; }
}

