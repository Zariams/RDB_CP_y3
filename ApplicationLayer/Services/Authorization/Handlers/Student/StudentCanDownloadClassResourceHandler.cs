using DomainLayer.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using DomainLayer.ValueObjects;

namespace ApplicationLayer.Services.Authorization.Handlers.Student
{
    // Resource: int classResourceId
    public sealed class StudentCanDownloadClassResourceHandler : AuthorizationHandler<Requirements.Student.StudentCanDownloadClassResourceRequirement, int>
    {
        private readonly IStudentRepository _students;
        private readonly IClassResourceRepository _resources;
        private readonly IClassSessionRepository _classes;
        private readonly ITopicRepository _topics;
        private readonly ICurriculumPlanRepository _curriculum;

        public StudentCanDownloadClassResourceHandler(
            IStudentRepository students,
            IClassResourceRepository resources,
            IClassSessionRepository classes,
            ITopicRepository topics,
            ICurriculumPlanRepository curriculum)
        {
            _students = students;
            _resources = resources;
            _classes = classes;
            _topics = topics;
            _curriculum = curriculum;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, Requirements.Student.StudentCanDownloadClassResourceRequirement requirement, int resourceId)
        {
            if (!context.User.IsInRole("Student")) return;
            var studentIdStr = context.User.FindFirst("StudentId")?.Value;
            if (!int.TryParse(studentIdStr, out var studentId)) return;

            var student = await _students.GetByIdAsync(studentId);
            var resource = await _resources.GetByIdAsync(resourceId);
            if (student == null || resource == null) return;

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

            var exists = _curriculum.Query(cp =>
                cp.Type == CurriculumPlanType.Discipline &&
                cp.SpecialityId == student.SpecialityId &&
                cp.EnrollYear == student.EnrollYear &&
                cp.DisciplineId == disciplineId).Any();

            if (exists) context.Succeed(requirement);
        }
    }
}


