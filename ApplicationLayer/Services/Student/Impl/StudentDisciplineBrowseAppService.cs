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

		// Recursively extract all discipline nodes from the hierarchy
		var allDisciplineNodes = ExtractDisciplineNodes(nodes);
		
		return allDisciplineNodes
			.Select(n => new StudentDisciplineListItemDto
			{
				DisciplineId = n.DisciplineId!.Value,
				DisciplineName = n.Name,
				SemesterName = GetSemesterName(n, nodes),
				PlannedHours = n.PlannedHours ?? 0
			})
			.OrderBy(d => d.SemesterName)
			.ThenBy(d => d.DisciplineName)
			.ToList();
	}

	public async Task<DisciplineContentDto> GetDisciplineContentAsync(int studentId, int disciplineId, CancellationToken cancellationToken = default)
	{
		var user = _httpContextAccessor.HttpContext?.User;
		// Authorization policy StudentCanAccessDiscipline handles enrollment validation
		await _authorization.AuthorizeAsync(user!, disciplineId, "StudentCanAccessDiscipline");

		var student = await _unitOfWork.Students.GetByIdAsync(studentId, cancellationToken);
		if (student?.SpecialityId == null)
		{
			return new DisciplineContentDto();
		}

		// Get discipline name
		var discipline = await _unitOfWork.Disciplines.GetByIdAsync(disciplineId, cancellationToken);
		var disciplineName = discipline?.Name ?? string.Empty;

		// Build content tree
		var topics = await _unitOfWork.Topics.ListAsync(t => t.DisciplineId == disciplineId, cancellationToken);
		var topicIds = topics.Select(t => t.Id).ToList();
		var classes = await _unitOfWork.ClassSessions.ListAsync(c => (c.DisciplineId == disciplineId) || topicIds.Contains(c.TopicId), cancellationToken);
		var classIds = classes.Select(c => c.Id).ToList();
		var resources = await _unitOfWork.ClassResources.ListAsync(r => classIds.Contains(r.ClassId ?? -1), cancellationToken);

		// Submission summaries to compute status
		// Handle multiple submissions per class by taking the latest one
		var submissionSummaries = await _submissionService.GetSubmissionsByDisciplineForStudentAsync(disciplineId, studentId, cancellationToken);
		var submittedByClass = submissionSummaries
			.GroupBy(s => s.ClassId)
			.ToDictionary(g => g.Key, g => g.OrderByDescending(s => s.SubmittedAtUtc).First());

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
				DisciplineName = disciplineName
			},
			Topics = topicDtos
		};
	}

	private static IReadOnlyList<DomainLayer.ValueObjects.CurriculumPlanNode> ExtractDisciplineNodes(
		IReadOnlyList<DomainLayer.ValueObjects.CurriculumPlanNode> nodes)
	{
		var result = new List<DomainLayer.ValueObjects.CurriculumPlanNode>();
		
		foreach (var node in nodes)
		{
			// If this node is a discipline, add it
			if (node.Type == DomainLayer.ValueObjects.CurriculumPlanType.Discipline && node.DisciplineId.HasValue)
			{
				result.Add(node);
			}
			
			// Recursively process children
			if (node.Children != null && node.Children.Count > 0)
			{
				result.AddRange(ExtractDisciplineNodes(node.Children));
			}
		}
		
		return result;
	}

	private static string GetSemesterName(
		DomainLayer.ValueObjects.CurriculumPlanNode disciplineNode,
		IReadOnlyList<DomainLayer.ValueObjects.CurriculumPlanNode> rootNodes)
	{
		// Find the parent semester node by traversing up the hierarchy
		foreach (var root in rootNodes)
		{
			var semester = FindParentSemester(disciplineNode, root);
			if (semester != null)
			{
				return semester.Name;
			}
		}
		
		return string.Empty;
	}

	private static DomainLayer.ValueObjects.CurriculumPlanNode? FindParentSemester(
		DomainLayer.ValueObjects.CurriculumPlanNode targetNode,
		DomainLayer.ValueObjects.CurriculumPlanNode currentNode)
	{
		// Check if current node is a semester and contains the target discipline
		if (currentNode.Type == DomainLayer.ValueObjects.CurriculumPlanType.Semester)
		{
			if (ContainsNode(currentNode, targetNode))
			{
				return currentNode;
			}
		}
		
		// Recursively search children
		if (currentNode.Children != null)
		{
			foreach (var child in currentNode.Children)
			{
				var found = FindParentSemester(targetNode, child);
				if (found != null)
				{
					return found;
				}
			}
		}
		
		return null;
	}

	private static bool ContainsNode(
		DomainLayer.ValueObjects.CurriculumPlanNode parent,
		DomainLayer.ValueObjects.CurriculumPlanNode target)
	{
		if (parent.Children == null)
		{
			return false;
		}
		
		foreach (var child in parent.Children)
		{
			if (child.Id == target.Id)
			{
				return true;
			}
			
			if (ContainsNode(child, target))
			{
				return true;
			}
		}
		
		return false;
	}
}


