using System;

namespace ApplicationLayer.DTOs.Student;

public sealed class ClassMarkDto
{
	public int ClassId { get; set; }
	public string ClassName { get; set; } = string.Empty;
	public int? DisciplineId { get; set; }
	public string DisciplineName { get; set; } = string.Empty;
	public byte MarkHundred { get; set; }
	public byte MaxMark { get; set; }
	public DateTime EvaluationDate { get; set; }
}

public sealed class DisciplineMarkDto
{
	public int DisciplineId { get; set; }
	public string DisciplineName { get; set; } = string.Empty;
	public byte MarkHundred { get; set; }
	public string MarkNational { get; set; } = string.Empty;
	public DateTime EvaluationDate { get; set; }
}


