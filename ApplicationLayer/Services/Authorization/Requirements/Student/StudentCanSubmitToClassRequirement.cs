using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Requirements.Student
{
    public sealed class StudentCanSubmitToClassRequirement : IAuthorizationRequirement
    {
        public static readonly StudentCanSubmitToClassRequirement Instance = new();
        private StudentCanSubmitToClassRequirement() { }
    }
}


