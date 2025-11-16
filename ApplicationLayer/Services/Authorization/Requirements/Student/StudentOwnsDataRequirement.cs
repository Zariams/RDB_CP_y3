using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Requirements.Student
{
    public sealed class StudentOwnsDataRequirement : IAuthorizationRequirement
    {
        public static readonly StudentOwnsDataRequirement Instance = new();
        private StudentOwnsDataRequirement() { }
    }
}

