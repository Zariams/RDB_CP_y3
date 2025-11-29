using ApplicationLayer.DTOs.Public.Teacher;
using DomainLayer.Entities;
using DomainLayer.Exceptions;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using DomainLayer.Interfaces;

namespace ApplicationLayer.Services.Teacher.Impl;

public sealed class TeacherSubmissionReviewAppService : ITeacherSubmissionReviewAppService
{
	private readonly IStudentSubmissionService _submissionService;
	private readonly IStudentAssessmentService _assessmentService;
	private readonly IDisciplineContentService _disciplineContentService;
	private readonly IStudentDirectoryService _studentDirectoryService;
	private readonly ITeacherDisciplineService _teacherDisciplineService;
	private readonly IAuthorizationService _authorizationService;
	private readonly IHttpContextAccessor _httpContextAccessor;
	private readonly IUnitOfWork _unitOfWork;

	public TeacherSubmissionReviewAppService(
		IStudentSubmissionService submissionService, 
		IStudentAssessmentService assessmentService, 
		IDisciplineContentService disciplineContentService,
		IStudentDirectoryService studentDirectoryService,
		ITeacherDisciplineService teacherDisciplineService,
		IAuthorizationService authorizationService, 
		IHttpContextAccessor httpContextAccessor, 
		IUnitOfWork unitOfWork)
	{
		_submissionService = submissionService;
		_assessmentService = assessmentService;
		_disciplineContentService = disciplineContentService;
		_studentDirectoryService = studentDirectoryService;
		_teacherDisciplineService = teacherDisciplineService;
		_authorizationService = authorizationService;
		_httpContextAccessor = httpContextAccessor;
		_unitOfWork = unitOfWork;
	}

	public async Task<PagedResult<TeacherSubmissionListItemDto>> GetSubmissionsAsync(int teacherId, SubmissionTeacherFilter filter, CancellationToken ct)
	{
		var user = _httpContextAccessor.HttpContext?.User ?? throw new UnauthorizedAccessException();
		if (filter.ClassId.HasValue)
		{
			var classAuth = await _authorizationService.AuthorizeAsync(user, filter.ClassId.Value, "TeacherCanManageClass");
			if (!classAuth.Succeeded) throw new UnauthorizedAccessException();
		}
		else if (filter.DisciplineId.HasValue)
		{
			var discAuth = await _authorizationService.AuthorizeAsync(user, filter.DisciplineId.Value, "TeacherOwnsDiscipline");
			if (!discAuth.Succeeded) throw new UnauthorizedAccessException();
		}

		IReadOnlyList<StudentSubmissionSummary> summaries;
		if (filter.ClassId.HasValue)
		{
			summaries = await _submissionService.GetSubmissionsByClassAsync(filter.ClassId.Value, ct);
		}
		else if (filter.DisciplineId.HasValue)
		{
			summaries = await _submissionService.GetSubmissionsByDisciplineAsync(filter.DisciplineId.Value, ct);
		}
		else
		{
			summaries = await _submissionService.GetGradePendingSubmissionsAsync(ct);
		}

		if (!string.IsNullOrWhiteSpace(filter.Status))
		{
			var status = filter.Status;
			summaries = summaries
				.Where(s => status.Equals("pending", StringComparison.OrdinalIgnoreCase) ? !s.IsGraded : s.IsGraded)
				.ToList();
		}

		var total = summaries.Count;
		var page = Math.Max(1, filter.Page);
		var pageSize = Math.Clamp(filter.PageSize, 1, 200);
		// Submission summaries already have decrypted student names and discipline names from domain service
		var items = summaries
			.Skip((page - 1) * pageSize)
			.Take(pageSize)
			.Select(s => new TeacherSubmissionListItemDto
			{
				SubmissionId = s.SubmissionId,
				StudentId = s.StudentId,
				StudentName = s.StudentFullName ?? $"Студент {s.StudentId}",
				ClassId = s.ClassId,
				ClassName = s.ClassName,
				DisciplineName = s.DisciplineName ?? string.Empty,
				SubmittedAt = s.SubmittedAtUtc,
				Status = s.IsGraded ? "graded" : "pending",
				MarkHundred = s.Grade
			})
			.ToList();

		return new PagedResult<TeacherSubmissionListItemDto>
		{
			Items = items,
			TotalCount = total
		};
	}

	public async Task<TeacherSubmissionDetailDto> GetSubmissionAsync(int teacherId, int submissionId, CancellationToken ct)
	{
		var user = _httpContextAccessor.HttpContext?.User ?? throw new UnauthorizedAccessException();
		var auth = await _authorizationService.AuthorizeAsync(user, submissionId, "TeacherCanViewAndGradeSubmission");
		if (!auth.Succeeded) throw new UnauthorizedAccessException();

		// Try to find in pending submissions first (most common case)
		var pending = await _submissionService.GetGradePendingSubmissionsAsync(ct);
		var found = pending.FirstOrDefault(x => x.SubmissionId == submissionId);
		
		// If not found in pending, we need to search in all submissions
		// Since we don't have a GetSubmissionById method, we'll query the repository directly
		// This is acceptable as we've already authorized the access
		// Get max mark for the class
		int maxMark = 100;
		if (found != null)
		{
			var classForMaxMark = await _unitOfWork.ClassSessions.GetByIdAsync(found.ClassId, ct);
			maxMark = classForMaxMark?.MaxMark ?? 100;
		}
		else
		{
			// Load submission using GetByIdAsync (no Query())
			var submission = await _unitOfWork.StudentSubmissions.GetByIdAsync(submissionId, ct);
			
			if (submission == null)
			{
				throw new KeyNotFoundException($"Submission {submissionId} not found.");
			}

			// Load related entities separately
			var classSession = await _unitOfWork.ClassSessions.GetByIdAsync(submission.ClassId, ct);
			Topic? topic = null;
			Discipline? discipline = null;
			if (classSession != null && classSession.TopicId != 0)
			{
				topic = await _unitOfWork.Topics.GetByIdAsync(classSession.TopicId, ct);
				if (topic != null)
				{
					discipline = await _unitOfWork.Disciplines.GetByIdAsync(topic.DisciplineId, ct);
				}
			}

			// Load student separately using GetByIdAsync (which uses raw SQL with AES_DECRYPT)
			var student = await _unitOfWork.Students.GetByIdAsync(submission.StudentId, ct);
			if (student == null)
			{
				throw new KeyNotFoundException($"Student {submission.StudentId} not found.");
			}

			// Load attachments separately
			var allAttachments = await _unitOfWork.StudentSubmissionAttachments.ListAsync(
				a => a.SubmissionId == submissionId, ct);

			// Load marks separately
			var allMarks = await _unitOfWork.StudentClassMarks.ListAsync(
				m => m.SubmissionId == submissionId, ct);

			// Load teachers for marks
			var teacherIds = allMarks
				.Where(m => m.TeacherId.HasValue && m.TeacherId.Value != 0)
				.Select(m => m.TeacherId!.Value)
				.Distinct()
				.ToList();
			var teachers = new Dictionary<int, DomainLayer.Entities.Teacher>();
			foreach (var markTeacherId in teacherIds)
			{
				var teacher = await _unitOfWork.Teachers.GetByIdAsync(markTeacherId, ct);
				if (teacher != null)
				{
					teachers[markTeacherId] = teacher;
				}
			}

			// Get max mark from class
			maxMark = classSession?.MaxMark ?? 100;

			// Build the summary manually
			var studentName = student.GetFullName();
			var className = classSession?.Name ?? string.Empty;
			var disciplineId = discipline?.Id ?? (classSession?.DisciplineId ?? 0);
			var disciplineName = discipline?.Name ?? string.Empty;

			var latestMark = allMarks
				.OrderByDescending(m => m.EvaluationDate)
				.FirstOrDefault();

			var teacherName = latestMark != null 
				&& latestMark.TeacherId.HasValue 
				&& latestMark.TeacherId.Value != 0 
				&& teachers.ContainsKey(latestMark.TeacherId.Value)
				? $"{teachers[latestMark.TeacherId.Value].LastName} {teachers[latestMark.TeacherId.Value].FirstName}"
				: null;

			found = new StudentSubmissionSummary(
				submission.Id,
				submission.StudentId,
				submission.ClassId,
				disciplineId,
				disciplineName,
				className,
				studentName,
				latestMark != null,
				latestMark != null ? (byte?)latestMark.MarkHundred : null,
				null,
				teacherName,
				submission.TextAnswer,
				allAttachments
					.OrderBy(a => a.FileName)
					.Select(a => new StudentSubmissionAttachmentInfo(
						a.Id,
						a.FileName,
						a.FilePath,
						a.ContentType ?? string.Empty,
						a.FileSize))
					.ToList(),
				submission.SubmittedAt);
		}

		return new TeacherSubmissionDetailDto
		{
			SubmissionId = found.SubmissionId,
			StudentId = found.StudentId,
			StudentName = found.StudentFullName ?? string.Empty,
			ClassId = found.ClassId,
			ClassName = found.ClassName,
			SubmittedAt = found.SubmittedAtUtc,
			SubmittedText = found.TextAnswer ?? string.Empty,
			MarkHundred = found.Grade,
			MaxMark = maxMark,
			Attachments = found.Attachments?.Select(a => new SubmissionAttachmentDto
			{
				Id = a.AttachmentId,
				FileName = a.FileName,
				FilePath = a.FilePath,
				ContentType = a.ContentType,
				FileSize = a.FileSize
			}).ToList() ?? new List<SubmissionAttachmentDto>()
		};
	}

	public async Task GradeSubmissionAsync(int teacherId, int submissionId, RecordClassMarkCommand cmd, CancellationToken ct)
	{
		var user = _httpContextAccessor.HttpContext?.User ?? throw new UnauthorizedAccessException();
		var auth = await _authorizationService.AuthorizeAsync(user, submissionId, "TeacherCanViewAndGradeSubmission");
		if (!auth.Succeeded) throw new UnauthorizedAccessException();

		var request = new StudentClassMarkCreateRequest(
			cmd.StudentId,
			cmd.ClassId,
			(byte)cmd.MarkHundred,
			cmd.EvaluationDate,
			teacherId,
			null,
			submissionId);
		await _assessmentService.RecordClassMarkAsync(request, ct);
		await _unitOfWork.SaveChangesAsync(ct);
	}

	public async Task<ClassGradingDto> GetClassGradingAsync(int teacherId, int disciplineId, int classId, CancellationToken ct)
	{
		var user = _httpContextAccessor.HttpContext?.User ?? throw new UnauthorizedAccessException();
		// Authorize that teacher can manage this class
		var classAuth = await _authorizationService.AuthorizeAsync(user, classId, "TeacherCanManageClass");
		if (!classAuth.Succeeded) throw new UnauthorizedAccessException();
		
		// Get class session details
		var classSession = await _disciplineContentService.GetClassSessionAsync(classId, ct);
		if (classSession == null)
		{
			throw new KeyNotFoundException($"Class session {classId} was not found.");
		}

		// Get discipline name from teacher roles
		var roles = await _teacherDisciplineService.GetTeacherRolesAsync(teacherId, ct);
		var disciplineRole = roles.FirstOrDefault(r => r.DisciplineId == disciplineId);
		var disciplineName = disciplineRole.DisciplineId == disciplineId ? disciplineRole.DisciplineName : string.Empty;

		// Get all enrolled students for the discipline
		var enrolledStudents = await _studentDirectoryService.ListByDisciplineAsync(disciplineId, ct);
		
		// Get all submissions for this class
		var classSubmissions = await _submissionService.GetSubmissionsByClassAsync(classId, ct);
		var submissionsByStudent = classSubmissions
			.GroupBy(s => s.StudentId)
			.ToDictionary(g => g.Key, g => g.First());
		
		// Get all marks for students in this class
		var studentsWithMarks = new Dictionary<int, (int Mark, DateTime Date)>();
		foreach (var student in enrolledStudents)
		{
			var marks = await _assessmentService.GetClassMarksByClassAsync(student.StudentId, classId, ct);
			var bestMark = marks.FirstOrDefault(m => m.IsBestTry == true);
			if (bestMark != null)
			{
				studentsWithMarks[student.StudentId] = (bestMark.MarkHundred, bestMark.EvaluationDate);
			}
		}

		// Build student grading list
		var studentGrading = enrolledStudents.Select(s =>
		{
			var studentName = string.IsNullOrWhiteSpace(s.MiddleName)
				? $"{s.LastName} {s.FirstName}".Trim()
				: $"{s.LastName} {s.FirstName} {s.MiddleName}".Trim();
			
			var submission = submissionsByStudent.GetValueOrDefault(s.StudentId);
			var hasMark = studentsWithMarks.TryGetValue(s.StudentId, out var markData);
			
			return new StudentClassGradingDto
			{
				StudentId = s.StudentId,
				StudentName = studentName,
				CurrentMark = hasMark ? markData.Mark : null,
				EvaluationDate = hasMark ? markData.Date : null,
				HasSubmission = submission != null,
				SubmissionId = submission?.SubmissionId
			};
		})
		.OrderBy(s => s.StudentName)
		.ToList();

		return new ClassGradingDto
		{
			ClassId = classId,
			ClassName = classSession.Name,
			DisciplineId = disciplineId,
			DisciplineName = disciplineName,
			MaxMark = classSession.MaxMark,
			Students = studentGrading
		};
	}

	public async Task RecordClassMarkWithoutSubmissionAsync(int teacherId, RecordClassMarkCommand cmd, CancellationToken ct)
	{
		var user = _httpContextAccessor.HttpContext?.User ?? throw new UnauthorizedAccessException();
		// Authorize that teacher can record marks for this class
		var auth = await _authorizationService.AuthorizeAsync(user, cmd.ClassId, "TeacherCanRecordClassMark");
		if (!auth.Succeeded) throw new UnauthorizedAccessException();

		// Record mark without submission (SubmissionId will be null)
		var request = new StudentClassMarkCreateRequest(
			cmd.StudentId,
			cmd.ClassId,
			(byte)cmd.MarkHundred,
			cmd.EvaluationDate,
			teacherId,
			null,
			null); // No submission ID
		await _assessmentService.RecordClassMarkAsync(request, ct);
		await _unitOfWork.SaveChangesAsync(ct);
	}

	public async Task UpdateGradeAsync(int teacherId, int submissionId, UpdateClassMarkCommand cmd, CancellationToken ct)
	{
		var user = _httpContextAccessor.HttpContext?.User ?? throw new UnauthorizedAccessException();
		var auth = await _authorizationService.AuthorizeAsync(user, submissionId, "TeacherCanViewAndGradeSubmission");
		if (!auth.Succeeded) throw new UnauthorizedAccessException();

		var request = new StudentClassMarkUpdateRequest(
			0,
			0,
			1,
			(byte)cmd.MarkHundred,
			DateTime.UtcNow,
			teacherId,
			submissionId);
		await _assessmentService.UpdateClassMarkAsync(request, ct);
		await _unitOfWork.SaveChangesAsync(ct);
	}

	public async Task RemoveGradeAsync(int teacherId, int submissionId, CancellationToken ct)
	{
		var user = _httpContextAccessor.HttpContext?.User ?? throw new UnauthorizedAccessException();
		var auth = await _authorizationService.AuthorizeAsync(user, submissionId, "TeacherCanViewAndGradeSubmission");
		if (!auth.Succeeded) throw new UnauthorizedAccessException();

		var key = new StudentClassMarkKey(0, 0, 1);
		await _assessmentService.RemoveClassMarkAsync(key, ct);
		await _unitOfWork.SaveChangesAsync(ct);
	}
}


