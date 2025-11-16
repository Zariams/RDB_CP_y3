using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Requirements
{
    public sealed class TeacherManageClassRequirement : IAuthorizationRequirement
    {
        public static readonly TeacherManageClassRequirement Instance = new();
        private TeacherManageClassRequirement() { }
    }
}



