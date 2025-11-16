using DomainLayer.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;

namespace ApplicationLayer.Services.Authorization.Handlers
{
	// Resource type: ClassId (int)
	public sealed class TeacherManageClassHandler : AuthorizationHandler<Requirements.TeacherManageClassRequirement, int>
	{
		private readonly IClassSessionRepository _classes;
		private readonly ITeacherDisciplineRoleRepository _roles;
		private readonly IMemoryCache _cache;

		public TeacherManageClassHandler(IClassSessionRepository classes, ITeacherDisciplineRoleRepository roles, IMemoryCache cache)
		{
			_classes = classes;
			_roles = roles;
			_cache = cache;
		}

		protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, Requirements.TeacherManageClassRequirement requirement, int classId)
		{
			if (!context.User.IsInRole("Teacher")) return;
			var teacherIdStr = context.User.FindFirst("TeacherId")?.Value;
			if (!int.TryParse(teacherIdStr, out var teacherId)) return;

			var @class = await _classes.GetByIdAsync(classId);
			if (@class == null) return;
			var disciplineId = @class.DisciplineId;

			var cacheKey = $"auth:tdr:{teacherId}:{disciplineId}";
			var hasAssignment = await _cache.GetOrCreateAsync(cacheKey, async entry =>
			{
				entry.SetAbsoluteExpiration(TimeSpan.FromMinutes(2));
				return await Task.FromResult(_roles.Query(x => x.TeacherId == teacherId && x.DisciplineId == disciplineId).Any());
			});

			if (hasAssignment) context.Succeed(requirement);
		}
	}
}

