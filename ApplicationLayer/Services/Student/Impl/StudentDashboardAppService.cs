using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ApplicationLayer.DTOs.Student;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Repositories;
using DomainLayer.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace ApplicationLayer.Services.Student.Impl;

public sealed class StudentDashboardAppService : IStudentDashboardAppService
{
	private readonly IAuthorizationService _authorization;
	private readonly IHttpContextAccessor _httpContextAccessor;
	private readonly IStudentRepository _studentRepository;
	private readonly ICurriculumPlanningService _curriculumPlanningService;
	private readonly IStudentAssessmentService _studentAssessmentService;
	private readonly IUnitOfWork _unitOfWork;

	public StudentDashboardAppService(
		IAuthorizationService authorization,
		IHttpContextAccessor httpContextAccessor,
		IStudentRepository studentRepository,
		ICurriculumPlanningService curriculumPlanningService,
		IStudentAssessmentService studentAssessmentService,
		IUnitOfWork unitOfWork)
	{
		_authorization = authorization;
		_httpContextAccessor = httpContextAccessor;
		_studentRepository = studentRepository;
		_curriculumPlanningService = curriculumPlanningService;
		_studentAssessmentService = studentAssessmentService;
		_unitOfWork = unitOfWork;
	}

	public async Task<StudentDashboardDto> GetDashboardAsync(int studentId, CancellationToken cancellationToken = default)
	{
		var user = _httpContextAccessor.HttpContext?.User;
		await _authorization.AuthorizeAsync(user!, new { studentId }, "StudentOwnsData");

		var student = await _studentRepository.GetByIdAsync(studentId, cancellationToken);
		if (student == null || !student.SpecialityId.HasValue)
		{
			return new StudentDashboardDto();
		}

		var curriculum = await _curriculumPlanningService
			.GetCurrentSemesterCurriculumAsync(student.SpecialityId.Value, student.EnrollYear, cancellationToken);

		var disciplines = curriculum
			.Where(n => n.Type == DomainLayer.ValueObjects.CurriculumPlanType.Discipline && n.DisciplineId.HasValue)
			.Select(n => new CurrentDisciplineDto
			{
				DisciplineId = n.DisciplineId!.Value,
				DisciplineName = n.Name,
				SemesterName = string.Empty,
				PlannedHours = n.PlannedHours ?? 0
			})
			.OrderBy(d => d.DisciplineName)
			.ToList();

		var latestClassMarks = (await _studentAssessmentService.GetClassMarksAsync(studentId, cancellationToken))
			.OrderByDescending(m => m.EvaluationDate)
			.Take(5)
			.Select(m => new LatestMarkDto
			{
				ClassId = m.ClassId,
				ContextName = m.Class?.Name ?? string.Empty,
				MarkHundred = m.MarkHundred,
				MarkNational = string.Empty,
				EvaluationDate = m.EvaluationDate
			})
			.ToList();

		return new StudentDashboardDto
		{
			CurrentDisciplines = disciplines,
			LatestMarks = latestClassMarks
		};
	}
}


