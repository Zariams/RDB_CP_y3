using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Requirements.Student
{
    public sealed class StudentCanViewOwnMarksRequirement : IAuthorizationRequirement
    {
        public static readonly StudentCanViewOwnMarksRequirement Instance = new();
        private StudentCanViewOwnMarksRequirement() { }
    }
}


