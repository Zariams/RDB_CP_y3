using System.Linq;
using System.Threading.Tasks;
using ApplicationLayer.Services.Authorization.Requirements.Student;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Repositories;
using DomainLayer.ValueObjects;
using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Handlers.Student;

public sealed class StudentCanAccessDisciplineHandler
	: AuthorizationHandler<StudentCanAccessDisciplineRequirement, int>
{
	private readonly IUnitOfWork _unitOfWork;

	public StudentCanAccessDisciplineHandler(IUnitOfWork unitOfWork)
	{
		_unitOfWork = unitOfWork;
	}

	protected override async Task HandleRequirementAsync(
		AuthorizationHandlerContext context,
		StudentCanAccessDisciplineRequirement requirement,
		int disciplineId)
	{
		// Require Student role and StudentId claim
		if (!context.User.IsInRole("Student"))
		{
			return;
		}

		var studentIdClaim = context.User.FindFirst("StudentId")?.Value;
		if (string.IsNullOrWhiteSpace(studentIdClaim) || !int.TryParse(studentIdClaim, out var studentId))
		{
			return;
		}

		var student = await _unitOfWork.Students.GetByIdAsync(studentId);
		if (student?.SpecialityId == null)
		{
			return;
		}

		// Verify enrollment: curriculum has a discipline node matching student's speciality/enroll year
		var plans = await _unitOfWork.CurriculumPlans.ListAsync(cp =>
			cp.Type == CurriculumPlanType.Discipline
			&& cp.DisciplineId == disciplineId
			&& cp.SpecialityId == student.SpecialityId
			&& cp.EnrollYear == student.EnrollYear);

		if (plans.Any())
		{
			context.Succeed(requirement);
		}
	}
}


