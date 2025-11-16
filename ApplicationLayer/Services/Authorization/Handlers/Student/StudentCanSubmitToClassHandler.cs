using DomainLayer.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using DomainLayer.ValueObjects;

namespace ApplicationLayer.Services.Authorization.Handlers.Student
{
    // Resource: int classId
    public sealed class StudentCanSubmitToClassHandler : AuthorizationHandler<Requirements.Student.StudentCanSubmitToClassRequirement, int>
    {
        private readonly IStudentRepository _students;
        private readonly IClassSessionRepository _classes;
        private readonly ICurriculumPlanRepository _curriculum;

        public StudentCanSubmitToClassHandler(IStudentRepository students, IClassSessionRepository classes, ICurriculumPlanRepository curriculum)
        {
            _students = students;
            _classes = classes;
            _curriculum = curriculum;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, Requirements.Student.StudentCanSubmitToClassRequirement requirement, int classId)
        {
            if (!context.User.IsInRole("Student")) return;
            var studentIdStr = context.User.FindFirst("StudentId")?.Value;
            if (!int.TryParse(studentIdStr, out var studentId)) return;

            var student = await _students.GetByIdAsync(studentId);
            var cls = await _classes.GetByIdAsync(classId);
            if (student == null || cls == null) return;

            var disciplineId = cls.DisciplineId;
            if (disciplineId == null) return;

            // Enrollment check via curriculum plan (no semester restriction here)
            var exists = _curriculum.Query(cp =>
                cp.Type == CurriculumPlanType.Discipline &&
                cp.SpecialityId == student.SpecialityId &&
                cp.EnrollYear == student.EnrollYear &&
                cp.DisciplineId == disciplineId).Any();

            if (exists) context.Succeed(requirement);
        }
    }
}


