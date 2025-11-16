using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Requirements
{
    public sealed class TeacherManageTopicRequirement : IAuthorizationRequirement
    {
        public static readonly TeacherManageTopicRequirement Instance = new();
        private TeacherManageTopicRequirement() { }
    }
}



