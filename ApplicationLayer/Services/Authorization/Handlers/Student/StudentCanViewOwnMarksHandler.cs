using Microsoft.AspNetCore.Authorization;

namespace ApplicationLayer.Services.Authorization.Handlers.Student
{
    // Resource: int studentId
    public sealed class StudentCanViewOwnMarksHandler : AuthorizationHandler<Requirements.Student.StudentCanViewOwnMarksRequirement, int>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, Requirements.Student.StudentCanViewOwnMarksRequirement requirement, int studentId)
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


