using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Requirements
{
    public sealed class TeacherManageClassResourceRequirement : IAuthorizationRequirement
    {
        public static readonly TeacherManageClassResourceRequirement Instance = new();
        private TeacherManageClassResourceRequirement() { }
    }
}



