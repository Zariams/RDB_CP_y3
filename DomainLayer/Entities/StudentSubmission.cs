using System;
using System.Collections.Generic;
using DomainLayer.ValueObjects;

namespace DomainLayer.Entities;

public class StudentSubmission
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int ClassId { get; set; }
    public DateTime SubmittedAt { get; set; }
    public SubmissionType SubmissionType { get; set; } = SubmissionType.File;
    public string? TextAnswer { get; set; }

    public Student? Student { get; set; }
    public ClassSession? Class { get; set; }
    public ICollection<StudentSubmissionAttachment> Attachments { get; set; } = new List<StudentSubmissionAttachment>();
    public ICollection<StudentClassMark> ClassMarks { get; set; } = new List<StudentClassMark>();
}
