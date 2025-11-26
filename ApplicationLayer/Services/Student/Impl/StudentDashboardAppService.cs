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

		// Recursively extract all discipline nodes from the hierarchy
		var allDisciplineNodes = ExtractDisciplineNodes(curriculum);
		
		var disciplines = allDisciplineNodes
			.Select(n => new CurrentDisciplineDto
			{
				DisciplineId = n.DisciplineId!.Value,
				DisciplineName = n.Name,
				SemesterName = GetSemesterName(n, curriculum),
				PlannedHours = n.PlannedHours ?? 0
			})
			.OrderBy(d => d.DisciplineName)
			.ToList();

		var latestClassMarks = (await _studentAssessmentService.GetClassMarksAsync(studentId, cancellationToken))
			.OrderByDescending(m => m.EvaluationDate)
			.Take(5)
			.Select(m =>
			{
				// Get discipline ID - either directly from class or through topic
				int? disciplineId = m.Class?.DisciplineId;
				string disciplineName = m.Class?.Discipline?.Name ?? string.Empty;
				
				if (!disciplineId.HasValue && m.Class?.Topic != null)
				{
					disciplineId = m.Class.Topic.DisciplineId;
					disciplineName = m.Class.Topic.Discipline?.Name ?? string.Empty;
				}
				
				return new LatestMarkDto
				{
					ClassId = m.ClassId,
					ClassName = m.Class?.Name ?? string.Empty,
					DisciplineId = disciplineId,
					DisciplineName = disciplineName,
					MarkHundred = m.MarkHundred,
					MaxMark = m.Class?.MaxMark ?? 100,
					MarkNational = string.Empty,
					EvaluationDate = m.EvaluationDate
				};
			})
			.ToList();

		return new StudentDashboardDto
		{
			CurrentDisciplines = disciplines,
			LatestMarks = latestClassMarks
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
		// Since we have a flat list of root nodes, we need to search for the semester parent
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


