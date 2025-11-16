using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ApplicationLayer.DTOs.Student;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace ApplicationLayer.Services.Student.Impl;

public sealed class StudentDisciplineBrowseAppService : IStudentDisciplineBrowseAppService
{
	private readonly IAuthorizationService _authorization;
	private readonly IHttpContextAccessor _httpContextAccessor;
	private readonly ICurriculumPlanningService _curriculumPlanningService;
	private readonly IStudentSubmissionService _submissionService;
	private readonly IUnitOfWork _unitOfWork;

	public StudentDisciplineBrowseAppService(
		IAuthorizationService authorization,
		IHttpContextAccessor httpContextAccessor,
		ICurriculumPlanningService curriculumPlanningService,
		IStudentSubmissionService submissionService,
		IUnitOfWork unitOfWork)
	{
		_authorization = authorization;
		_httpContextAccessor = httpContextAccessor;
		_curriculumPlanningService = curriculumPlanningService;
		_submissionService = submissionService;
		_unitOfWork = unitOfWork;
	}

	public async Task<IReadOnlyList<StudentDisciplineListItemDto>> GetMyDisciplinesAsync(int studentId, bool onlyCurrentSemester, CancellationToken cancellationToken = default)
	{
		var student = await _unitOfWork.Students.GetByIdAsync(studentId, cancellationToken);
		if (student == null || !student.SpecialityId.HasValue)
		{
			return new List<StudentDisciplineListItemDto>();
		}

		var nodes = onlyCurrentSemester
			? await _curriculumPlanningService.GetCurrentSemesterCurriculumAsync(student.SpecialityId.Value, student.EnrollYear, cancellationToken)
			: await _curriculumPlanningService.GetCurriculumAsync(student.SpecialityId.Value, student.EnrollYear, cancellationToken);

		return nodes
			.Where(n => n.Type == CurriculumPlanType.Discipline && n.DisciplineId.HasValue)
			.Select(n => new StudentDisciplineListItemDto
			{
				DisciplineId = n.DisciplineId!.Value,
				DisciplineName = n.Name,
				SemesterName = string.Empty,
				PlannedHours = n.PlannedHours ?? 0
			})
			.OrderBy(d => d.SemesterName)
			.ThenBy(d => d.DisciplineName)
			.ToList();
	}

	public async Task<DisciplineContentDto> GetDisciplineContentAsync(int studentId, int disciplineId, CancellationToken cancellationToken = default)
	{
		var user = _httpContextAccessor.HttpContext?.User;
		await _authorization.AuthorizeAsync(user!, disciplineId, "StudentCanAccessDiscipline");

		// Validate enrollment via curriculum
		var student = await _unitOfWork.Students.GetByIdAsync(studentId, cancellationToken);
		if (student?.SpecialityId == null)
		{
			return new DisciplineContentDto();
		}

		var nodes = await _curriculumPlanningService.GetCurriculumAsync(student.SpecialityId.Value, student.EnrollYear, cancellationToken);
		var enrolled = nodes.Any(n => n.Type == CurriculumPlanType.Discipline && n.DisciplineId == disciplineId);
		if (!enrolled)
		{
			return new DisciplineContentDto();
		}

		// Build content tree
		var topics = await _unitOfWork.Topics.ListAsync(t => t.DisciplineId == disciplineId, cancellationToken);
		var topicIds = topics.Select(t => t.Id).ToList();
		var classes = await _unitOfWork.ClassSessions.ListAsync(c => (c.DisciplineId == disciplineId) || topicIds.Contains(c.TopicId), cancellationToken);
		var classIds = classes.Select(c => c.Id).ToList();
		var resources = await _unitOfWork.ClassResources.ListAsync(r => classIds.Contains(r.ClassId ?? -1), cancellationToken);

		// Submission summaries to compute status
		var submissionSummaries = await _submissionService.GetSubmissionsByDisciplineForStudentAsync(disciplineId, studentId, cancellationToken);
		var submittedByClass = submissionSummaries.ToDictionary(s => s.ClassId, s => s);

		var classLookup = classes
			.GroupBy(c => c.TopicId)
			.ToDictionary(g => g.Key, g => g.ToList());

		var resourcesLookup = resources
			.GroupBy(r => r.ClassId)
			.ToDictionary(g => g.Key, g => g.ToList());

		var topicDtos = topics
			.OrderBy(t => t.OrderNumber)
			.Select(t =>
			{
				var classDtos = (classLookup.TryGetValue(t.Id, out var perTopic) ? perTopic : new List<DomainLayer.Entities.ClassSession>())
					.OrderBy(c => c.Name)
					.Select(c =>
					{
						submittedByClass.TryGetValue(c.Id, out var sub);
						var resList = resourcesLookup.TryGetValue(c.Id, out var rs) ? rs : new List<DomainLayer.Entities.ClassResource>();
						return new ClassNodeDto
						{
							ClassId = c.Id,
							ClassName = c.Name,
							MaxMark = c.MaxMark,
							Status = new ClassStatusDto
							{
								Submitted = sub != null,
								Graded = sub?.IsGraded ?? false,
								LatestMarkHundred = sub?.Grade,
								LatestMarkNational = sub?.GradeNational
							},
							Resources = resList.Select(r => new ClassResourceDto
							{
								ResourceId = r.Id,
								FileName = r.DisplayName ?? string.Empty,
								ContentType = r.ContentType ?? "application/octet-stream"
							}).ToList()
						};
					})
					.ToList();

				return new TopicNodeDto
				{
					TopicId = t.Id,
					TopicName = t.Name,
					Order = t.OrderNumber,
					Classes = classDtos
				};
			})
			.ToList();

		return new DisciplineContentDto
		{
			Header = new DisciplineHeaderDto
			{
				DisciplineId = disciplineId,
				DisciplineName = topics.FirstOrDefault()?.Discipline?.Name ?? string.Empty
			},
			Topics = topicDtos
		};
	}
}


