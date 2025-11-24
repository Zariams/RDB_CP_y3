using System;
using System.Collections.Generic;

namespace ApplicationLayer.DTOs.Student;

public sealed class CurrentDisciplineDto
{
	public int DisciplineId { get; set; }
	public string DisciplineName { get; set; } = string.Empty;
	public string SemesterName { get; set; } = string.Empty;
	public int PlannedHours { get; set; }
}

public sealed class LatestMarkDto
{
	public int? ClassId { get; set; }
	public string ClassName { get; set; } = string.Empty;
	public int? DisciplineId { get; set; }
	public string DisciplineName { get; set; } = string.Empty;
	public byte MarkHundred { get; set; }
	public byte MaxMark { get; set; }
	public string MarkNational { get; set; } = string.Empty;
	public DateTime EvaluationDate { get; set; }
}

public sealed class StudentDashboardDto
{
	public IReadOnlyList<CurrentDisciplineDto> CurrentDisciplines { get; set; } = Array.Empty<CurrentDisciplineDto>();
	public IReadOnlyList<LatestMarkDto> LatestMarks { get; set; } = Array.Empty<LatestMarkDto>();
}


