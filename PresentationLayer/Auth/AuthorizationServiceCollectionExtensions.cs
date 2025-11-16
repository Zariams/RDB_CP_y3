using ApplicationLayer.Services.Authorization;
using ApplicationLayer.Services.Authorization.Handlers;
using ApplicationLayer.Services.Authorization.Handlers.Student;
using ApplicationLayer.Services.Authorization.Requirements;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace PresentationLayer.Auth
{
    public static class AuthorizationServiceCollectionExtensions
    {
        public static IServiceCollection AddAppAuthorization(this IServiceCollection services)
        {
            services.AddAuthorization(options =>
            {
                // Teacher policies
                options.AddPolicy(AuthorizationPolicies.TeacherOwnsDiscipline, policy =>
                {
                    policy.RequireRole("Teacher");
                    policy.Requirements.Add(OwnsDisciplineRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.TeacherCanManageTopic, policy =>
                {
                    policy.RequireRole("Teacher");
                    policy.Requirements.Add(TeacherManageTopicRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.TeacherCanManageClass, policy =>
                {
                    policy.RequireRole("Teacher");
                    policy.Requirements.Add(TeacherManageClassRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.TeacherCanManageClassResource, policy =>
                {
                    policy.RequireRole("Teacher");
                    policy.Requirements.Add(TeacherManageClassResourceRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.TeacherCanViewAndGradeSubmission, policy =>
                {
                    policy.RequireRole("Teacher");
                    policy.Requirements.Add(TeacherViewAndGradeSubmissionRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.TeacherCanRecordClassMark, policy =>
                {
                    policy.RequireRole("Teacher");
                    policy.Requirements.Add(TeacherRecordClassMarkRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.TeacherCanPropagateToDisciplineMark, policy =>
                {
                    policy.RequireRole("Teacher");
                    policy.Requirements.Add(TeacherPropagateToDisciplineMarkRequirement.Instance);
                });

                // Student policies
                options.AddPolicy(AuthorizationPolicies.StudentOwnsData, policy =>
                {
                    policy.RequireRole("Student");
                    policy.Requirements.Add(ApplicationLayer.Services.Authorization.Requirements.Student.StudentOwnsDataRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.StudentCanSubmitToClass, policy =>
                {
                    policy.RequireRole("Student");
                    policy.Requirements.Add(ApplicationLayer.Services.Authorization.Requirements.Student.StudentCanSubmitToClassRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.StudentCanDownloadClassResource, policy =>
                {
                    policy.RequireRole("Student");
                    policy.Requirements.Add(ApplicationLayer.Services.Authorization.Requirements.Student.StudentCanDownloadClassResourceRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.StudentCanViewOwnMarks, policy =>
                {
                    policy.RequireRole("Student");
                    policy.Requirements.Add(ApplicationLayer.Services.Authorization.Requirements.Student.StudentCanViewOwnMarksRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.StudentCanViewOwnSubmissions, policy =>
                {
                    policy.RequireRole("Student");
                    policy.Requirements.Add(ApplicationLayer.Services.Authorization.Requirements.Student.StudentCanViewOwnSubmissionsRequirement.Instance);
                });
                options.AddPolicy(AuthorizationPolicies.StudentCanViewOwnRatings, policy =>
                {
                    policy.RequireRole("Student");
                    policy.Requirements.Add(ApplicationLayer.Services.Authorization.Requirements.Student.StudentCanViewOwnRatingsRequirement.Instance);
                });
            });

            // Handlers
            services.AddScoped<IAuthorizationHandler, OwnsDisciplineHandler>();
            services.AddScoped<IAuthorizationHandler, TeacherManageTopicHandler>();
            services.AddScoped<IAuthorizationHandler, TeacherManageClassHandler>();
            services.AddScoped<IAuthorizationHandler, TeacherManageClassResourceHandler>();
            services.AddScoped<IAuthorizationHandler, TeacherViewAndGradeSubmissionHandler>();
            services.AddScoped<IAuthorizationHandler, TeacherRecordClassMarkHandler>();
            services.AddScoped<IAuthorizationHandler, TeacherPropagateToDisciplineMarkHandler>();

            services.AddScoped<IAuthorizationHandler, StudentOwnsDataHandler>();
            services.AddScoped<IAuthorizationHandler, StudentCanSubmitToClassHandler>();
            services.AddScoped<IAuthorizationHandler, StudentCanDownloadClassResourceHandler>();
            services.AddScoped<IAuthorizationHandler, StudentCanViewOwnMarksHandler>();
            services.AddScoped<IAuthorizationHandler, StudentCanViewOwnSubmissionsHandler>();
            services.AddScoped<IAuthorizationHandler, StudentCanViewOwnRatingsHandler>();

            // Caching used by several handlers
            services.AddMemoryCache();

            return services;
        }
    }
}


