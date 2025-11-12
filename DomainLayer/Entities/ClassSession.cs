using System.Collections.Generic;
using DomainLayer.ValueObjects;

namespace DomainLayer.Entities;

public class ClassSession
{
    public int Id { get; set; }
    public int TopicId { get; set; }
    public ClassType ClassType { get; set; } = ClassType.Lecture;
    public string Name { get; set; } = string.Empty;
    public int? DisciplineId { get; set; }
    public byte MaxMark { get; set; }

    public Topic? Topic { get; set; }
    public Discipline? Discipline { get; set; }
    public ICollection<StudentClassMark> StudentMarks { get; set; } = new List<StudentClassMark>();
    public ICollection<ClassResource> Resources { get; set; } = new List<ClassResource>();
    public ICollection<StudentSubmission> Submissions { get; set; } = new List<StudentSubmission>();
}

