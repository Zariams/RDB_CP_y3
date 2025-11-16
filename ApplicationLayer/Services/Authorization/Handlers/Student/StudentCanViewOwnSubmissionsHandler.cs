using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Handlers.Student
{
    // Resource: int studentId
    public sealed class StudentCanViewOwnSubmissionsHandler : AuthorizationHandler<Requirements.Student.StudentCanViewOwnSubmissionsRequirement, int>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, Requirements.Student.StudentCanViewOwnSubmissionsRequirement requirement, int studentId)
        {
            if (!context.User.IsInRole("Student")) return Task.CompletedTask;
            var claim = context.User.FindFirst("StudentId")?.Value;
            if (int.TryParse(claim, out var claimId) && claimId == studentId)
            {
                context.Succeed(requirement);
            }
            return Task.CompletedTask;
        }
    }
}


