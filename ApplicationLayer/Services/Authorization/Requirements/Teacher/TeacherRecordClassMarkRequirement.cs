using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Requirements
{
    public sealed class TeacherRecordClassMarkRequirement : IAuthorizationRequirement
    {
        public static readonly TeacherRecordClassMarkRequirement Instance = new();
        private TeacherRecordClassMarkRequirement() { }
    }
}



