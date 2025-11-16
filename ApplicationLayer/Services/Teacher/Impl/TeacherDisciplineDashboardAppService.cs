using ApplicationLayer.DTOs.Public.Teacher;
using DomainLayer.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace ApplicationLayer.Services.Teacher.Impl;

public sealed class TeacherDisciplineDashboardAppService : ITeacherDisciplineDashboardAppService
{
	private readonly IStudentSubmissionService _submissionService;
	private readonly ITeacherDisciplineService _teacherDisciplineService;
	private readonly IAuthorizationService _authorizationService;
	private readonly IHttpContextAccessor _httpContextAccessor;

	public TeacherDisciplineDashboardAppService(
		IStudentSubmissionService submissionService,
		ITeacherDisciplineService teacherDisciplineService,
		IAuthorizationService authorizationService,
		IHttpContextAccessor httpContextAccessor)
	{
		_submissionService = submissionService;
		_teacherDisciplineService = teacherDisciplineService;
		_authorizationService = authorizationService;
		_httpContextAccessor = httpContextAccessor;
	}

	public async Task<TeacherDisciplineDashboardDto> GetDashboardAsync(int teacherId, int disciplineId, bool onlyCurrentSemester, CancellationToken ct)
	{
		var user = _httpContextAccessor.HttpContext?.User ?? throw new UnauthorizedAccessException();
		var auth = await _authorizationService.AuthorizeAsync(user, disciplineId, "TeacherOwnsDiscipline");
		if (!auth.Succeeded) throw new UnauthorizedAccessException();

		var roles = await _teacherDisciplineService.GetTeacherRolesAsync(teacherId, ct);
		var role = roles.FirstOrDefault(r => r.DisciplineId == disciplineId);

		var pending = await _submissionService.GetGradePendingSubmissionsByDisciplineAsync(disciplineId, ct);
		var progress = await _submissionService.GetSubmissionProgressForDisciplineAsync(disciplineId, ct);

		var completion = progress.Classes
			.Select(c => new StudentCompletionRowDto
			{
				StudentId = 0,
				StudentName = string.Empty,
				CompletedClasses = c.GradedCount,
				TotalClasses = c.ExpectedStudents
			})
			.ToList();

		var pendingDtos = pending.Select(p => new PendingSubmissionRowDto
		{
			SubmissionId = p.SubmissionId,
			StudentId = p.StudentId,
			StudentName = p.StudentFullName,
			ClassId = p.ClassId,
			ClassName = p.ClassName,
			SubmittedAt = p.SubmittedAtUtc,
			Status = p.IsGraded ? "graded" : "pending"
		}).ToList();

		return new TeacherDisciplineDashboardDto
		{
			Header = new DisciplineHeaderDto
			{
				DisciplineId = disciplineId,
				DisciplineName = role.DisciplineName,
				SemesterName = null
			},
			Completion = completion,
			Pending = pendingDtos
		};
	}
}


