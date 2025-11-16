using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;
using DomainLayer.Interfaces.Repositories;

namespace ApplicationLayer.Services.Authorization.Handlers
{
    // Resource type: DisciplineId (int)
    public sealed class TeacherPropagateToDisciplineMarkHandler : AuthorizationHandler<Requirements.TeacherPropagateToDisciplineMarkRequirement, int>
    {
        private readonly ITeacherDisciplineRoleRepository _roles;
        private readonly IMemoryCache _cache;

        public TeacherPropagateToDisciplineMarkHandler(ITeacherDisciplineRoleRepository roles, IMemoryCache cache)
        {
            _roles = roles;
            _cache = cache;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, Requirements.TeacherPropagateToDisciplineMarkRequirement requirement, int disciplineId)
        {
            if (!context.User.IsInRole("Teacher")) return;
            var teacherIdStr = context.User.FindFirst("TeacherId")?.Value;
            if (!int.TryParse(teacherIdStr, out var teacherId)) return;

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


