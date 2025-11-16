using System;
using System.Collections.Generic;

namespace ApplicationLayer.DTOs.Student;

public sealed class StudentDisciplineListItemDto
{
	public int DisciplineId { get; set; }
	public string DisciplineName { get; set; } = string.Empty;
	public string SemesterName { get; set; } = string.Empty;
	public int PlannedHours { get; set; }
}

public sealed class DisciplineContentDto
{
	public DisciplineHeaderDto Header { get; set; } = new();
	public IReadOnlyList<TopicNodeDto> Topics { get; set; } = Array.Empty<TopicNodeDto>();
}

public sealed class DisciplineHeaderDto
{
	public int DisciplineId { get; set; }
	public string DisciplineName { get; set; } = string.Empty;
}

public sealed class TopicNodeDto
{
	public int TopicId { get; set; }
	public string TopicName { get; set; } = string.Empty;
	public int Order { get; set; }
	public IReadOnlyList<ClassNodeDto> Classes { get; set; } = Array.Empty<ClassNodeDto>();
}

public sealed class ClassNodeDto
{
	public int ClassId { get; set; }
	public string ClassName { get; set; } = string.Empty;
	public byte MaxMark { get; set; }
	public ClassStatusDto Status { get; set; } = new();
	public IReadOnlyList<ClassResourceDto> Resources { get; set; } = Array.Empty<ClassResourceDto>();
}

public sealed class ClassStatusDto
{
	public bool Submitted { get; set; }
	public bool Graded { get; set; }
	public byte? LatestMarkHundred { get; set; }
	public string? LatestMarkNational { get; set; }
}

public sealed class ClassResourceDto
{
	public int ResourceId { get; set; }
	public string FileName { get; set; } = string.Empty;
	public string ContentType { get; set; } = string.Empty;
}


