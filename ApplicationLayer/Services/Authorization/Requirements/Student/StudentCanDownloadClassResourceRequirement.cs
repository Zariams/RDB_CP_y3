using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Requirements.Student
{
    public sealed class StudentCanDownloadClassResourceRequirement : IAuthorizationRequirement
    {
        public static readonly StudentCanDownloadClassResourceRequirement Instance = new();
        private StudentCanDownloadClassResourceRequirement() { }
    }
}


