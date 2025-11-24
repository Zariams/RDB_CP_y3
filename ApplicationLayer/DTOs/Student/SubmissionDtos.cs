using System;
using System.Collections.Generic;
using System.IO;

namespace ApplicationLayer.DTOs.Student;

public sealed class StudentSubmissionListItemDto
{
	public int SubmissionId { get; set; }
	public int ClassId { get; set; }
	public int DisciplineId { get; set; }
	public string ClassName { get; set; } = string.Empty;
	public string DisciplineName { get; set; } = string.Empty;
	public bool IsGraded { get; set; }
	public byte? Grade { get; set; }
	public string? GradeNational { get; set; }
	public DateTime SubmittedAtUtc { get; set; }
}

public sealed class FileUploadDto
{
	public string FileName { get; set; } = string.Empty;
	public string ContentType { get; set; } = "application/octet-stream";
	public Stream Content { get; set; } = Stream.Null;
	public long SizeBytes { get; set; }
}

public sealed class SubmissionFilter
{
	public int? DisciplineId { get; set; }
	public int? TopicId { get; set; }
	public string? Status { get; set; }
	public int Page { get; set; } = 1;
	public int PageSize { get; set; } = 20;
}

public sealed class PagedResult<T>
{
	public int Total { get; set; }
	public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
}

public sealed class StudentSubmissionDetailDto
{
	public int SubmissionId { get; set; }
	public int ClassId { get; set; }
	public string? TextAnswer { get; set; }
	public DateTime SubmittedAtUtc { get; set; }
	public IReadOnlyList<StudentSubmissionAttachmentDetailDto> Attachments { get; set; } = Array.Empty<StudentSubmissionAttachmentDetailDto>();
}

public sealed class StudentSubmissionAttachmentDetailDto
{
	public int AttachmentId { get; set; }
	public string FileName { get; set; } = string.Empty;
	public string ContentType { get; set; } = string.Empty;
}


