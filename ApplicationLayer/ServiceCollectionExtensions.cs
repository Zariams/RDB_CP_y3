using ApplicationLayer.Services.Student;
using ApplicationLayer.Services.Student.Impl;
using ApplicationLayer.Services.Teacher;
using ApplicationLayer.Services.Teacher.Impl;
using Microsoft.Extensions.DependencyInjection;

namespace ApplicationLayer
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            // Application services (Student)
            services.AddScoped<IStudentDashboardAppService, StudentDashboardAppService>();
            services.AddScoped<IStudentDisciplineBrowseAppService, StudentDisciplineBrowseAppService>();
            services.AddScoped<IStudentSubmissionAppService, StudentSubmissionAppService>();
            services.AddScoped<IStudentMarksAppService, StudentMarksAppService>();

            // Application services (Teacher)
            services.AddScoped<ITeacherDisciplineDashboardAppService, TeacherDisciplineDashboardAppService>();
            services.AddScoped<ITeacherDisciplineContentAuthoringAppService, TeacherDisciplineContentAuthoringAppService>();
            services.AddScoped<ITeacherSubmissionReviewAppService, TeacherSubmissionReviewAppService>();
            services.AddScoped<ITeacherRosterQueriesAppService, TeacherRosterQueriesAppService>();

            // Application services (Admin)
            services.AddScoped<ApplicationLayer.Interfaces.Admin.IAdminIdentityOrchestrationService, ApplicationLayer.Services.Admin.AdminIdentityOrchestrationService>();
            services.AddScoped<ApplicationLayer.Interfaces.Admin.IAdminOrganizationService, ApplicationLayer.Services.Admin.AdminOrganizationService>();
            services.AddScoped<ApplicationLayer.Interfaces.Admin.IAdminCatalogService, ApplicationLayer.Services.Admin.AdminCatalogService>();
            services.AddScoped<ApplicationLayer.Interfaces.Admin.IAdminCurriculumService, ApplicationLayer.Services.Admin.AdminCurriculumService>();
            services.AddScoped<ApplicationLayer.Interfaces.Admin.IAdminDirectoryService, ApplicationLayer.Services.Admin.AdminDirectoryService>();
            services.AddScoped<ApplicationLayer.Interfaces.Admin.IAdminTeacherDisciplineRoleService, ApplicationLayer.Services.Admin.AdminTeacherDisciplineRoleService>();
            services.AddScoped<ApplicationLayer.Interfaces.Admin.IAdminMarksService, ApplicationLayer.Services.Admin.AdminMarksService>();
            services.AddScoped<ApplicationLayer.Interfaces.Admin.IAdminSubmissionService, ApplicationLayer.Services.Admin.AdminSubmissionService>();
            services.AddScoped<ApplicationLayer.Interfaces.Admin.IAdminRatingsService, ApplicationLayer.Services.Admin.AdminRatingsService>();
            services.AddScoped<ApplicationLayer.Interfaces.Admin.IAdminOperationsService, ApplicationLayer.Services.Admin.AdminOperationsService>();

            return services;
        }
    }
}
