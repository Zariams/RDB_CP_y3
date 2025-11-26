using ApplicationLayer.DTOs.Public.Teacher;
using DomainLayer.Interfaces.Repositories;
using DomainLayer.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace ApplicationLayer.Services.Teacher.Impl;

public sealed class TeacherDisciplineDashboardAppService : ITeacherDisciplineDashboardAppService
{
	private readonly IStudentSubmissionService _submissionService;
	private readonly ITeacherDisciplineService _teacherDisciplineService;
	private readonly IStudentAssessmentService _assessmentService;
	private readonly IDisciplineContentService _disciplineContentService;
	private readonly IStudentDirectoryService _studentDirectoryService;
	private readonly IAuthorizationService _authorizationService;
	private readonly IHttpContextAccessor _httpContextAccessor;
	private readonly ITopicRepository _topicRepository;
	private readonly IClassSessionRepository _classSessionRepository;
	private readonly IStudentClassMarkRepository _studentClassMarkRepository;

	public TeacherDisciplineDashboardAppService(
		IStudentSubmissionService submissionService,
		ITeacherDisciplineService teacherDisciplineService,
		IStudentAssessmentService assessmentService,
		IDisciplineContentService disciplineContentService,
		IStudentDirectoryService studentDirectoryService,
		IAuthorizationService authorizationService,
		IHttpContextAccessor httpContextAccessor,
		ITopicRepository topicRepository,
		IClassSessionRepository classSessionRepository,
		IStudentClassMarkRepository studentClassMarkRepository)
	{
		_submissionService = submissionService;
		_teacherDisciplineService = teacherDisciplineService;
		_assessmentService = assessmentService;
		_disciplineContentService = disciplineContentService;
		_studentDirectoryService = studentDirectoryService;
		_authorizationService = authorizationService;
		_httpContextAccessor = httpContextAccessor;
		_topicRepository = topicRepository;
		_classSessionRepository = classSessionRepository;
		_studentClassMarkRepository = studentClassMarkRepository;
	}

	public async Task<TeacherDisciplineDashboardDto> GetDashboardAsync(int teacherId, int disciplineId, bool onlyCurrentSemester, CancellationToken ct)
	{
		var user = _httpContextAccessor.HttpContext?.User ?? throw new UnauthorizedAccessException();
		var auth = await _authorizationService.AuthorizeAsync(user, disciplineId, "TeacherOwnsDiscipline");
		if (!auth.Succeeded) throw new UnauthorizedAccessException();

		var roles = await _teacherDisciplineService.GetTeacherRolesAsync(teacherId, ct);
		var role = roles.FirstOrDefault(r => r.DisciplineId == disciplineId);
		var disciplineName = role != null ? role.DisciplineName : string.Empty;

		var pending = await _submissionService.GetGradePendingSubmissionsByDisciplineAsync(disciplineId, ct);
		var progress = await _submissionService.GetSubmissionProgressForDisciplineAsync(disciplineId, ct);

		// Get all enrolled students with their names using proper student directory service
		var enrolledStudents = await _studentDirectoryService.ListByDisciplineAsync(disciplineId, ct);
		var enrolledStudentIds = enrolledStudents.Select(s => s.StudentId).ToList();
		
		// Build student info map from enrolled students (names are already decrypted by domain service)
		// Construct full name from LastName, FirstName, MiddleName
		var studentInfoMap = enrolledStudents
			.ToDictionary(
				s => s.StudentId,
				s => string.IsNullOrWhiteSpace(s.MiddleName)
					? $"{s.LastName} {s.FirstName}".Trim()
					: $"{s.LastName} {s.FirstName} {s.MiddleName}".Trim());
		
		// Get class IDs and MaxMark from progress summary and class sessions
		var classIds = progress.Classes.Select(c => c.ClassId).ToHashSet();
		var totalClasses = progress.Classes.Count;
		
		// Get MaxMark for each class using domain service (without loading students)
		var classMaxMarks = new Dictionary<int, byte>();
		var totalMaxMarks = 0;
		foreach (var classInfo in progress.Classes)
		{
			var classSession = await _disciplineContentService.GetClassSessionAsync(classInfo.ClassId, ct);
			if (classSession != null)
			{
				classMaxMarks[classInfo.ClassId] = classSession.MaxMark;
				totalMaxMarks += classSession.MaxMark;
			}
		}

		// Get class marks for each student using domain service
		// We'll get marks per student and filter to discipline classes in memory
		var studentMarksMap = new Dictionary<int, List<(int ClassId, byte MarkHundred, DateTime EvaluationDate)>>();
		
		foreach (var studentId in enrolledStudentIds)
		{
			// Get all marks for this student (domain service method)
			var studentMarks = await _assessmentService.GetClassMarksAsync(studentId, ct);
			
			// Filter to only best try marks for classes in this discipline
			var relevantMarks = studentMarks
				.Where(m => m.IsBestTry == true && classIds.Contains(m.ClassId))
				.Select(m => (m.ClassId, m.MarkHundred, m.EvaluationDate))
				.ToList();
			
			if (relevantMarks.Any())
			{
				studentMarksMap[studentId] = relevantMarks;
			}
		}

		// Build completion data for ALL enrolled students
		var studentCompletion = enrolledStudentIds
			.Select(studentId =>
			{
				var studentName = studentInfoMap.GetValueOrDefault(studentId, $"Студент {studentId}");
				var marks = studentMarksMap.GetValueOrDefault(studentId, new List<(int ClassId, byte MarkHundred, DateTime EvaluationDate)>());
				var markedClasses = marks.Select(m => m.ClassId).Distinct().Count();
				var totalMarks = marks.Sum(m => m.MarkHundred);
				var latestMark = marks
					.OrderByDescending(m => m.EvaluationDate)
					.Select(m => (int?)m.MarkHundred)
					.FirstOrDefault();
				var overallMark = totalMarks;

				return new StudentCompletionRowDto
				{
					StudentId = studentId,
					StudentName = studentName,
					CompletedClasses = markedClasses,
					TotalClasses = totalClasses,
					LatestMarkHundred = latestMark,
					OverallMarkHundred = overallMark
				};
			})
			.OrderBy(s => s.StudentName)
			.ToList();

		var pendingDtos = pending.Select(p => new PendingSubmissionRowDto
		{
			SubmissionId = p.SubmissionId,
			StudentId = p.StudentId,
			StudentName = p.StudentFullName ?? $"Студент {p.StudentId}",
			ClassId = p.ClassId,
			ClassName = p.ClassName,
			SubmittedAt = p.SubmittedAtUtc,
			Status = p.IsGraded ? "graded" : "pending"
		}).ToList();

		// Calculate topic and class statistics
		var allSubmissions = await _submissionService.GetSubmissionsByDisciplineAsync(disciplineId, ct);
		
		// Get classes for the discipline with their topics
		var classes = _classSessionRepository.Query(cls =>
			(cls.DisciplineId.HasValue && cls.DisciplineId == disciplineId) ||
			(cls.Topic != null && cls.Topic.DisciplineId == disciplineId))
			.Select(cls => new
			{
				cls.Id,
				cls.Name,
				TopicId = cls.TopicId,
				TopicName = cls.Topic != null ? cls.Topic.Name : string.Empty
			})
			.ToList();
		
		// Create class to topic mapping
		var classToTopicMap = classes.ToDictionary(c => c.Id, c => (c.TopicId, c.TopicName));
		
		// Group submissions by class
		var submissionsByClass = allSubmissions
			.GroupBy(s => s.ClassId)
			.ToDictionary(g => g.Key, g => g.ToList());
		
		// Get all class IDs for the discipline
		var classIdsSet = classes.Select(c => c.Id).ToHashSet();
		
		// Get all marks for classes in this discipline
		// Query marks directly to get all marks, not just those linked to submissions
		var allMarks = _studentClassMarkRepository.Query(m => classIdsSet.Contains(m.ClassId))
			.Select(m => new { m.ClassId, m.StudentId, m.IsBestTry })
			.ToList();
		
		// Group marks by class (count distinct students with marks per class)
		var marksByClass = allMarks
			.Where(m => m.IsBestTry == true)
			.GroupBy(m => m.ClassId)
			.ToDictionary(g => g.Key, g => g.Select(m => m.StudentId).Distinct().Count());
		
		// Calculate class statistics
		var classStatistics = classes
			.Select(cls =>
			{
				var classSubmissions = submissionsByClass.GetValueOrDefault(cls.Id, new List<DomainLayer.ValueObjects.StudentSubmissionSummary>());
				var totalSubmissions = classSubmissions.Count;
				// Total marks = count of distinct students with marks for this class (marks can exist without submissions)
				var totalMarks = marksByClass.GetValueOrDefault(cls.Id, 0);
				var awaitingGrading = classSubmissions.Count(s => !s.IsGraded);
				
				return new ClassStatisticsDto
				{
					ClassId = cls.Id,
					ClassName = cls.Name,
					TopicId = cls.TopicId,
					TopicName = cls.TopicName,
					TotalSubmissions = totalSubmissions,
					TotalMarks = totalMarks,
					SubmissionsAwaitingGrading = awaitingGrading
				};
			})
			.OrderBy(c => c.TopicName)
			.ThenBy(c => c.ClassName)
			.ToList();
		
		// Topic statistics not needed anymore - return empty list
		var topicStatistics = Array.Empty<TopicStatisticsDto>();

		return new TeacherDisciplineDashboardDto
		{
			Header = new DisciplineHeaderDto
			{
				DisciplineId = disciplineId,
				DisciplineName = disciplineName,
				SemesterName = null
			},
			Completion = studentCompletion,
			Pending = pendingDtos,
			TopicStatistics = topicStatistics,
			ClassStatistics = classStatistics
		};
	}
}


