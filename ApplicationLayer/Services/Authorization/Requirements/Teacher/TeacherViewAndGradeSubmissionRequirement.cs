using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Requirements
{
    public sealed class TeacherViewAndGradeSubmissionRequirement : IAuthorizationRequirement
    {
        public static readonly TeacherViewAndGradeSubmissionRequirement Instance = new();
        private TeacherViewAndGradeSubmissionRequirement() { }
    }
}



