using System.Collections.Generic;

namespace DomainLayer.Entities;

public class ClassSession
{
    public int Id { get; set; }
    public int TopicId { get; set; }
    public string ClassTypeId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int? DisciplineId { get; set; }
    public byte MaxMark { get; set; }

    public Topic? Topic { get; set; }
    public Discipline? Discipline { get; set; }
    public ICollection<StudentClassMark> StudentMarks { get; set; } = new List<StudentClassMark>();
}

