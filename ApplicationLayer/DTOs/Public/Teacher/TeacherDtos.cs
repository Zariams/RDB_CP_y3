namespace ApplicationLayer.DTOs.Public.Teacher
{
	public sealed class DisciplineStructureDto
	{
		public DisciplineHeaderDto Header { get; set; } = new DisciplineHeaderDto();
		public IReadOnlyList<TopicNodeDto> Topics { get; set; } = Array.Empty<TopicNodeDto>();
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
		public IReadOnlyList<ClassResourceDto> Resources { get; set; } = Array.Empty<ClassResourceDto>();
	}

	public sealed class ClassResourceDto
	{
		public int ResourceId { get; set; }
		public string FileName { get; set; } = string.Empty;
		public string ContentType { get; set; } = string.Empty;
		public string? FilePath { get; set; }
		public string? Url { get; set; }
		public long? FileSize { get; set; }
	}

	public sealed class TeacherDisciplineDashboardDto
	{
		public DisciplineHeaderDto Header { get; set; } = new DisciplineHeaderDto();
		public IReadOnlyList<StudentCompletionRowDto> Completion { get; set; } = Array.Empty<StudentCompletionRowDto>();
		public IReadOnlyList<PendingSubmissionRowDto> Pending { get; set; } = Array.Empty<PendingSubmissionRowDto>();
		public IReadOnlyList<TopicStatisticsDto> TopicStatistics { get; set; } = Array.Empty<TopicStatisticsDto>();
		public IReadOnlyList<ClassStatisticsDto> ClassStatistics { get; set; } = Array.Empty<ClassStatisticsDto>();
	}

	public sealed class TopicStatisticsDto
	{
		public int TopicId { get; set; }
		public string TopicName { get; set; } = string.Empty;
		public int Order { get; set; }
		public int TotalSubmissions { get; set; }
		public int TotalMarks { get; set; }
		public int SubmissionsAwaitingGrading { get; set; }
	}

	public sealed class ClassStatisticsDto
	{
		public int ClassId { get; set; }
		public string ClassName { get; set; } = string.Empty;
		public int TopicId { get; set; }
		public string TopicName { get; set; } = string.Empty;
		public int TotalSubmissions { get; set; }
		public int TotalMarks { get; set; }
		public int SubmissionsAwaitingGrading { get; set; }
	}

	public sealed class DisciplineHeaderDto
	{
		public int DisciplineId { get; set; }
		public string DisciplineName { get; set; } = string.Empty;
		public string? SemesterName { get; set; }
	}

	public sealed class StudentCompletionRowDto
	{
		public int StudentId { get; set; }
		public string StudentName { get; set; } = string.Empty;
		public int CompletedClasses { get; set; }
		public int TotalClasses { get; set; }
		public int? LatestMarkHundred { get; set; }
		public int? OverallMarkHundred { get; set; }
	}

	public sealed class PendingSubmissionRowDto
	{
		public int SubmissionId { get; set; }
		public int StudentId { get; set; }
		public string StudentName { get; set; } = string.Empty;
		public int ClassId { get; set; }
		public string ClassName { get; set; } = string.Empty;
		public DateTime SubmittedAt { get; set; }
		public string Status { get; set; } = string.Empty;
	}

	public sealed class TeacherDisciplineListItemDto
	{
		public int DisciplineId { get; set; }
		public string DisciplineName { get; set; } = string.Empty;
		public string Role { get; set; } = string.Empty;
	}

	public sealed class OrganizationNodeDto
	{
		public int Id { get; set; }
		public string Name { get; set; } = string.Empty;
		public string Type { get; set; } = string.Empty;
		public int? ParentId { get; set; }
	}

	public sealed class TeacherSubmissionListItemDto
	{
		public int SubmissionId { get; set; }
		public int StudentId { get; set; }
		public string StudentName { get; set; } = string.Empty;
		public int ClassId { get; set; }
		public string ClassName { get; set; } = string.Empty;
		public string DisciplineName { get; set; } = string.Empty;
		public DateTime SubmittedAt { get; set; }
		public string Status { get; set; } = string.Empty;
		public int? MarkHundred { get; set; }
	}

	public sealed class TeacherSubmissionDetailDto
	{
		public int SubmissionId { get; set; }
		public int StudentId { get; set; }
		public string StudentName { get; set; } = string.Empty;
		public int ClassId { get; set; }
		public string ClassName { get; set; } = string.Empty;
		public DateTime SubmittedAt { get; set; }
		public string SubmittedText { get; set; } = string.Empty;
		public int? MarkHundred { get; set; }
		public int MaxMark { get; set; }
		public IReadOnlyList<SubmissionAttachmentDto> Attachments { get; set; } = Array.Empty<SubmissionAttachmentDto>();
	}

	public sealed class SubmissionAttachmentDto
	{
		public int Id { get; set; }
		public string FileName { get; set; } = string.Empty;
		public string FilePath { get; set; } = string.Empty;
		public string? ContentType { get; set; }
		public long FileSize { get; set; }
	}

	public sealed class RecordClassMarkCommand
	{
		public int ClassId { get; set; }
		public int StudentId { get; set; }
		public int MarkHundred { get; set; }
		public DateTime EvaluationDate { get; set; }
	}

	public sealed class ClassGradingDto
	{
		public int ClassId { get; set; }
		public string ClassName { get; set; } = string.Empty;
		public int DisciplineId { get; set; }
		public string DisciplineName { get; set; } = string.Empty;
		public int MaxMark { get; set; }
		public IReadOnlyList<StudentClassGradingDto> Students { get; set; } = Array.Empty<StudentClassGradingDto>();
	}

	public sealed class StudentClassGradingDto
	{
		public int StudentId { get; set; }
		public string StudentName { get; set; } = string.Empty;
		public int? CurrentMark { get; set; }
		public DateTime? EvaluationDate { get; set; }
		public bool HasSubmission { get; set; }
		public int? SubmissionId { get; set; }
	}

	public sealed class UpdateClassMarkCommand
	{
		public int MarkHundred { get; set; }
	}



	public sealed class CreateTopicCommand
	{
		public string Name { get; set; } = string.Empty;
		public int Order { get; set; }
	}

	public sealed class UpdateTopicCommand
	{
		public string Name { get; set; } = string.Empty;
		public int Order { get; set; }
	}

	public sealed class CreateClassCommand
	{
		public string Name { get; set; } = string.Empty;
		public string Type { get; set; } = string.Empty;
		public int MaxMark { get; set; }
		public DateTime? DueDate { get; set; }
	}

	public sealed class UpdateClassCommand
	{
		public string Name { get; set; } = string.Empty;
		public string Type { get; set; } = string.Empty;
		public int MaxMark { get; set; }
		public DateTime? DueDate { get; set; }
	}

	public sealed class SubmissionTeacherFilter
	{
		public int? DisciplineId { get; set; }
		public int? TopicId { get; set; }
		public int? ClassId { get; set; }
		public string? Status { get; set; }
		public int Page { get; set; } = 1;
		public int PageSize { get; set; } = 20;
	}

	public sealed class PagedResult<T>
	{
		public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
		public int TotalCount { get; set; }
	}
}


