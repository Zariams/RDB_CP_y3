using ApplicationLayer.DTOs.Public.Teacher;
using DomainLayer.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace ApplicationLayer.Services.Teacher.Impl;

public sealed class TeacherRosterQueriesAppService : ITeacherRosterQueriesAppService
{
	private readonly ITeacherDisciplineService _teacherDisciplineService;
	private readonly ITeacherOrganizationService _teacherOrganizationService;
	private readonly IAuthorizationService _authorizationService;
	private readonly IHttpContextAccessor _httpContextAccessor;

	public TeacherRosterQueriesAppService(
		ITeacherDisciplineService teacherDisciplineService,
		ITeacherOrganizationService teacherOrganizationService,
		IAuthorizationService authorizationService,
		IHttpContextAccessor httpContextAccessor)
	{
		_teacherDisciplineService = teacherDisciplineService;
		_teacherOrganizationService = teacherOrganizationService;
		_authorizationService = authorizationService;
		_httpContextAccessor = httpContextAccessor;
	}

	public async Task<IReadOnlyList<TeacherDisciplineListItemDto>> GetMyDisciplinesAsync(int teacherId, CancellationToken ct)
	{
		EnsureTeacherRole();
		var roles = await _teacherDisciplineService.GetTeacherRolesAsync(teacherId, ct);
		return roles
			.Select(r => new TeacherDisciplineListItemDto
			{
				DisciplineId = r.DisciplineId,
				DisciplineName = r.DisciplineName,
				Role = r.Role.Value
			})
			.ToList();
	}

	public async Task<IReadOnlyList<OrganizationNodeDto>> GetMyOrganizationScopesAsync(int teacherId, CancellationToken ct)
	{
		EnsureTeacherRole();
		var orgs = await _teacherOrganizationService.GetTeacherOccupationsAsync(teacherId, ct);
		return orgs
			.Select(o => new OrganizationNodeDto
			{
				Id = o.OrganizationId,
				Name = o.OrganizationName,
				Type = o.OccupationType.Value,
				ParentId = null
			})
			.ToList();
	}

	private void EnsureTeacherRole()
	{
		var user = _httpContextAccessor.HttpContext?.User ?? throw new UnauthorizedAccessException();
		if (!user.IsInRole("Teacher")) throw new UnauthorizedAccessException();
	}
}


