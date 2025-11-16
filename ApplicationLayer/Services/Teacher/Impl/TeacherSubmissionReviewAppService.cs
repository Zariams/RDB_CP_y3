using ApplicationLayer.DTOs.Public.Teacher;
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
	private readonly IAuthorizationService _authorizationService;
	private readonly IHttpContextAccessor _httpContextAccessor;
	private readonly IUnitOfWork _unitOfWork;

	public TeacherSubmissionReviewAppService(IStudentSubmissionService submissionService, IStudentAssessmentService assessmentService, IAuthorizationService authorizationService, IHttpContextAccessor httpContextAccessor, IUnitOfWork unitOfWork)
	{
		_submissionService = submissionService;
		_assessmentService = assessmentService;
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
		var items = summaries
			.Skip((page - 1) * pageSize)
			.Take(pageSize)
			.Select(s => new TeacherSubmissionListItemDto
			{
				SubmissionId = s.SubmissionId,
				StudentId = s.StudentId,
				StudentName = s.StudentFullName,
				ClassId = s.ClassId,
				ClassName = s.ClassName,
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

		var pending = await _submissionService.GetGradePendingSubmissionsAsync(ct);
		var found = pending.FirstOrDefault(x => x.SubmissionId == submissionId);

		return new TeacherSubmissionDetailDto
		{
			SubmissionId = found.SubmissionId,
			StudentId = found.StudentId,
			StudentName = found.StudentFullName,
			ClassId = found.ClassId,
			ClassName = found.ClassName,
			SubmittedAt = found.SubmittedAtUtc,
			SubmittedText = found.TextAnswer ?? string.Empty,
			MarkHundred = found.Grade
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


