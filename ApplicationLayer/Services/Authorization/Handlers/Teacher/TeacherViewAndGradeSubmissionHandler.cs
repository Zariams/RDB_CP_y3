using DomainLayer.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Caching.Memory;

namespace ApplicationLayer.Services.Authorization.Handlers
{
    // Resource type: SubmissionId (int)
    public sealed class TeacherViewAndGradeSubmissionHandler : AuthorizationHandler<Requirements.TeacherViewAndGradeSubmissionRequirement, int>
    {
        private readonly IStudentSubmissionRepository _submissions;
        private readonly IClassSessionRepository _classes;
        private readonly ITeacherDisciplineRoleRepository _roles;
        private readonly IMemoryCache _cache;

        public TeacherViewAndGradeSubmissionHandler(
            IStudentSubmissionRepository submissions,
            IClassSessionRepository classes,
            ITeacherDisciplineRoleRepository roles,
            IMemoryCache cache)
        {
            _submissions = submissions;
            _classes = classes;
            _roles = roles;
            _cache = cache;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, Requirements.TeacherViewAndGradeSubmissionRequirement requirement, int submissionId)
        {
            if (!context.User.IsInRole("Teacher")) return;
            var teacherIdStr = context.User.FindFirst("TeacherId")?.Value;
            if (!int.TryParse(teacherIdStr, out var teacherId)) return;

            var submission = await _submissions.GetByIdAsync(submissionId);
            if (submission == null) return;

            var cls = await _classes.GetByIdAsync(submission.ClassId);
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


