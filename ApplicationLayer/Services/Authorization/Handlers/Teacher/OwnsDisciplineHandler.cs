using System.Security.Claims;
using DomainLayer.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;

namespace ApplicationLayer.Services.Authorization.Handlers
{
    // Resource type is DisciplineId (int)
    public sealed class OwnsDisciplineHandler : AuthorizationHandler<Requirements.OwnsDisciplineRequirement, int>
    {
        private readonly ITeacherDisciplineRoleRepository _teacherDisciplineRoleRepository;
        private readonly IMemoryCache _cache;

        public OwnsDisciplineHandler(
            ITeacherDisciplineRoleRepository teacherDisciplineRoleRepository,
            IMemoryCache cache)
        {
            _teacherDisciplineRoleRepository = teacherDisciplineRoleRepository;
            _cache = cache;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            Requirements.OwnsDisciplineRequirement requirement,
            int disciplineId)
        {
            if (!context.User.IsInRole("Teacher"))
            {
                return;
            }

            var teacherIdClaim = context.User.FindFirst("TeacherId")?.Value;
            if (!int.TryParse(teacherIdClaim, out var teacherId))
            {
                return;
            }

            var cacheKey = $"auth:tdr:{teacherId}:{disciplineId}";
            var hasAssignment = await _cache.GetOrCreateAsync(cacheKey, async entry =>
            {
                entry.SetAbsoluteExpiration(TimeSpan.FromMinutes(2));
                // Synchronous evaluation to avoid EF dependency in Application layer
                var exists = _teacherDisciplineRoleRepository
                    .Query(x => x.TeacherId == teacherId && x.DisciplineId == disciplineId)
                    .Any();
                return await Task.FromResult(exists);
            });

            if (hasAssignment)
            {
                context.Succeed(requirement);
            }
        }
    }
}


