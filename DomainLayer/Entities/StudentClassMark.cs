using System;

namespace DomainLayer.Entities;

public class StudentClassMark
{
    public int StudentId { get; set; }
    public int ClassId { get; set; }
    public byte MarkHundred { get; set; }
    public byte TryNumber { get; set; }
    public DateTime EvaluationDate { get; set; }
    public int? TeacherId { get; set; }
    public bool? IsBestTry { get; set; }
    public int? SubmissionId { get; set; }

    public Student? Student { get; set; }
    public ClassSession? Class { get; set; }
    public Teacher? Teacher { get; set; }
    public StudentSubmission? Submission { get; set; }
}

