using System.Collections.Generic;

namespace DomainLayer.Entities;

public class Topic
{
    public int Id { get; set; }
    public int DisciplineId { get; set; }
    public string Name { get; set; } = string.Empty;
    public byte OrderNumber { get; set; }

    public Discipline? Discipline { get; set; }
    public ICollection<ClassSession> Classes { get; set; } = new List<ClassSession>();
    public ICollection<ClassResource> Resources { get; set; } = new List<ClassResource>();
}

