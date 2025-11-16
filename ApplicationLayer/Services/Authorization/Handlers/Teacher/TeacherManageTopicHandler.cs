using System.Security.Claims;
using DomainLayer.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;

namespace ApplicationLayer.Services.Authorization.Handlers
{
    // Resource type: TopicId (int)
    public sealed class TeacherManageTopicHandler : AuthorizationHandler<Requirements.TeacherManageTopicRequirement, int>
    {
        private readonly ITopicRepository _topics;
        private readonly ITeacherDisciplineRoleRepository _roles;
        private readonly IMemoryCache _cache;

        public TeacherManageTopicHandler(ITopicRepository topics, ITeacherDisciplineRoleRepository roles, IMemoryCache cache)
        {
            _topics = topics;
            _roles = roles;
            _cache = cache;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, Requirements.TeacherManageTopicRequirement requirement, int topicId)
        {
            if (!context.User.IsInRole("Teacher")) return;

            var teacherIdStr = context.User.FindFirst("TeacherId")?.Value;
            if (!int.TryParse(teacherIdStr, out var teacherId)) return;

            var topic = await _topics.GetByIdAsync(topicId);
            if (topic == null) return;

            var cacheKey = $"auth:tdr:{teacherId}:{topic.DisciplineId}";
            var hasAssignment = await _cache.GetOrCreateAsync(cacheKey, async entry =>
            {
                entry.SetAbsoluteExpiration(TimeSpan.FromMinutes(2));
                return await Task.FromResult(_roles.Query(x => x.TeacherId == teacherId && x.DisciplineId == topic.DisciplineId).Any());
            });

            if (hasAssignment) context.Succeed(requirement);
        }
    }
}



