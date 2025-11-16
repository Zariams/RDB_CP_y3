using DomainLayer.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;

namespace ApplicationLayer.Services.Authorization.Handlers
{
    // Resource type: ClassId (int) — studentId not required for ownership check
    public sealed class TeacherRecordClassMarkHandler : AuthorizationHandler<Requirements.TeacherRecordClassMarkRequirement, int>
    {
        private readonly IClassSessionRepository _classes;
        private readonly ITeacherDisciplineRoleRepository _roles;
        private readonly IMemoryCache _cache;

        public TeacherRecordClassMarkHandler(IClassSessionRepository classes, ITeacherDisciplineRoleRepository roles, IMemoryCache cache)
        {
            _classes = classes;
            _roles = roles;
            _cache = cache;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, Requirements.TeacherRecordClassMarkRequirement requirement, int classId)
        {
            if (!context.User.IsInRole("Teacher")) return;
            var teacherIdStr = context.User.FindFirst("TeacherId")?.Value;
            if (!int.TryParse(teacherIdStr, out var teacherId)) return;

            var cls = await _classes.GetByIdAsync(classId);
            var disciplineId = cls?.DisciplineId;
            if (disciplineId == null) return;

            var cacheKey = $"auth:tdr:{teacherId}:{disciplineId}";
            var hasAssignment = await _cache.GetOrCreateAsync(cacheKey, async entry =>
            {
                entry.SetAbsoluteExpiration(TimeSpan.FromMinutes(2));
                return await Task.FromResult(_roles.Query(x => x.TeacherId == teacherId && x.DisciplineId == disciplineId.Value).Any());
            });

            if (hasAssignment) context.Succeed(requirement);
        }
    }
}


