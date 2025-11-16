using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Requirements.Student
{
    public sealed class StudentCanViewOwnRatingsRequirement : IAuthorizationRequirement
    {
        public static readonly StudentCanViewOwnRatingsRequirement Instance = new();
        private StudentCanViewOwnRatingsRequirement() { }
    }
}


