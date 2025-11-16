using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Requirements.Student
{
    public sealed class StudentCanViewOwnSubmissionsRequirement : IAuthorizationRequirement
    {
        public static readonly StudentCanViewOwnSubmissionsRequirement Instance = new();
        private StudentCanViewOwnSubmissionsRequirement() { }
    }
}


