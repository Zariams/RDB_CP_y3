using DomainLayer.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;

namespace ApplicationLayer.Services.Authorization.Handlers
{
    // Resource type: ClassResourceId (int)
    public sealed class TeacherManageClassResourceHandler : AuthorizationHandler<Requirements.TeacherManageClassResourceRequirement, int>
    {
        private readonly IClassResourceRepository _resources;
        private readonly IClassSessionRepository _classes;
        private readonly ITopicRepository _topics;
        private readonly ITeacherDisciplineRoleRepository _roles;
        private readonly IMemoryCache _cache;

        public TeacherManageClassResourceHandler(
            IClassResourceRepository resources,
            IClassSessionRepository classes,
            ITopicRepository topics,
            ITeacherDisciplineRoleRepository roles,
            IMemoryCache cache)
        {
            _resources = resources;
            _classes = classes;
            _topics = topics;
            _roles = roles;
            _cache = cache;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, Requirements.TeacherManageClassResourceRequirement requirement, int resourceId)
        {
            if (!context.User.IsInRole("Teacher")) return;
            var teacherIdStr = context.User.FindFirst("TeacherId")?.Value;
            if (!int.TryParse(teacherIdStr, out var teacherId)) return;

            var resource = await _resources.GetByIdAsync(resourceId);
            if (resource == null) return;

            int? disciplineId = null;
            if (resource.ClassId.HasValue)
            {
                var cls = await _classes.GetByIdAsync(resource.ClassId.Value);
                disciplineId = cls?.DisciplineId;
            }
            else if (resource.TopicId.HasValue)
            {
                var topic = await _topics.GetByIdAsync(resource.TopicId.Value);
                disciplineId = topic?.DisciplineId;
            }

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


