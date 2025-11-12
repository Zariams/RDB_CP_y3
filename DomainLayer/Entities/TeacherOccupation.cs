using System;
using DomainLayer.ValueObjects;

namespace DomainLayer.Entities;

public class TeacherOccupation
{
    public TeacherOccupationType OccupationType { get; set; } = TeacherOccupationType.Docent;
    public int OrganizationId { get; set; }
    public int TeacherId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }

    public UniversityOrganization? Organization { get; set; }
    public Teacher? Teacher { get; set; }
}
