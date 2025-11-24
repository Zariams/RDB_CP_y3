using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ApplicationLayer.DTOs.Student;
using DomainLayer.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace ApplicationLayer.Services.Student.Impl;

public sealed class StudentMarksAppService : IStudentMarksAppService
{
	private readonly IAuthorizationService _authorization;
	private readonly IHttpContextAccessor _httpContextAccessor;
	private readonly IStudentAssessmentService _assessmentService;

	public StudentMarksAppService(
		IAuthorizationService authorization,
		IHttpContextAccessor httpContextAccessor,
		IStudentAssessmentService assessmentService)
	{
		_authorization = authorization;
		_httpContextAccessor = httpContextAccessor;
		_assessmentService = assessmentService;
	}

	public async Task<IReadOnlyList<ClassMarkDto>> GetMyClassMarksAsync(int studentId, CancellationToken cancellationToken = default)
	{
		var user = _httpContextAccessor.HttpContext?.User;
		await _authorization.AuthorizeAsync(user!, new { studentId }, "StudentCanViewOwnMarks");

		var marks = await _assessmentService.GetClassMarksAsync(studentId, cancellationToken);
		return marks
			.Where(m => m.IsBestTry == true) // Only best try marks
			.OrderByDescending(m => m.EvaluationDate)
			.Select(m => new ClassMarkDto
			{
				ClassId = m.ClassId,
				ClassName = m.Class?.Name ?? string.Empty,
				DisciplineId = m.Class?.DisciplineId,
				DisciplineName = m.Class?.Discipline?.Name ?? string.Empty,
				MarkHundred = m.MarkHundred,
				MaxMark = m.Class?.MaxMark ?? 100,
				EvaluationDate = m.EvaluationDate
			})
			.ToList();
	}

	public async Task<IReadOnlyList<DisciplineMarkDto>> GetMyDisciplineMarksAsync(int studentId, CancellationToken cancellationToken = default)
	{
		var user = _httpContextAccessor.HttpContext?.User;
		await _authorization.AuthorizeAsync(user!, new { studentId }, "StudentCanViewOwnMarks");

		var marks = await _assessmentService.GetDisciplineMarksAsync(studentId, cancellationToken);
		return marks
			.Where(m => m.IsBestTry == true) // Only best try marks
			.OrderByDescending(m => m.EvaluationDate)
			.Select(m => new DisciplineMarkDto
			{
				DisciplineId = m.DisciplineId,
				DisciplineName = m.Discipline?.Name ?? string.Empty,
				MarkHundred = m.MarkHundred,
				MarkNational = m.MarkNational.ToString(),
				EvaluationDate = m.EvaluationDate
			})
			.ToList();
	}

	public async Task<IReadOnlyList<ClassMarkDto>> GetMyClassMarksByClassAsync(int studentId, int classId, CancellationToken cancellationToken = default)
	{
		var user = _httpContextAccessor.HttpContext?.User;
		await _authorization.AuthorizeAsync(user!, new { studentId }, "StudentCanViewOwnMarks");

		var marks = await _assessmentService.GetClassMarksByClassAsync(studentId, classId, cancellationToken);
		return marks
			.Where(m => m.IsBestTry == true) // Only best try marks
			.OrderByDescending(m => m.EvaluationDate)
			.Select(m => new ClassMarkDto
			{
				ClassId = m.ClassId,
				ClassName = m.Class?.Name ?? string.Empty,
				DisciplineId = m.Class?.DisciplineId,
				DisciplineName = m.Class?.Discipline?.Name ?? string.Empty,
				MarkHundred = m.MarkHundred,
				MaxMark = m.Class?.MaxMark ?? 100,
				EvaluationDate = m.EvaluationDate
			})
			.ToList();
	}

	public async Task<IReadOnlyList<DisciplineMarkDto>> GetMyDisciplineMarksByDisciplineAsync(int studentId, int disciplineId, CancellationToken cancellationToken = default)
	{
		var user = _httpContextAccessor.HttpContext?.User;
		await _authorization.AuthorizeAsync(user!, new { studentId }, "StudentCanViewOwnMarks");

		var marks = await _assessmentService.GetDisciplineMarksByDisciplineAsync(studentId, disciplineId, cancellationToken);
		return marks
			.Where(m => m.IsBestTry == true) // Only best try marks
			.OrderByDescending(m => m.EvaluationDate)
			.Select(m => new DisciplineMarkDto
			{
				DisciplineId = m.DisciplineId,
				DisciplineName = m.Discipline?.Name ?? string.Empty,
				MarkHundred = m.MarkHundred,
				MarkNational = m.MarkNational.ToString(),
				EvaluationDate = m.EvaluationDate
			})
			.ToList();
	}
}


