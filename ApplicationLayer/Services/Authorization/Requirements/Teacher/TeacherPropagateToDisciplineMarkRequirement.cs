using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Requirements
{
    public sealed class TeacherPropagateToDisciplineMarkRequirement : IAuthorizationRequirement
    {
        public static readonly TeacherPropagateToDisciplineMarkRequirement Instance = new();
        private TeacherPropagateToDisciplineMarkRequirement() { }
    }
}



