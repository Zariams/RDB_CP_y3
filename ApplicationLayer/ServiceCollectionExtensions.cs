using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;
using InfrastructureLayer.Persistence.Repositories;
using InfrastructureLayer.Persistence.UnitOfWork;
using InfrastructureLayer.Services.Implementation;
using InfrastructureLayer.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ApplicationLayer.Services.Student;
using ApplicationLayer.Services.Student.Impl;
using ApplicationLayer.Services.Teacher;
using ApplicationLayer.Services.Teacher.Impl;
using DomainLayer.Interfaces.Services;
using DomainLayer.Services;

namespace ApplicationLayer
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddApplicationPersistenceServices(this IServiceCollection services)
        {
            // Repositories
            services.AddScoped<ICurriculumPlanRepository, CurriculumPlanRepository>();
            services.AddScoped<IClassSessionRepository, ClassSessionRepository>();
            services.AddScoped<IDisciplineRepository, DisciplineRepository>();
            services.AddScoped<IStudentRepository, StudentRepository>();
            services.AddScoped<IStudentClassMarkRepository, StudentClassMarkRepository>();
            services.AddScoped<IStudentDisciplineMarkRepository, StudentDisciplineMarkRepository>();
            services.AddScoped<IStudentSubmissionRepository, StudentSubmissionRepository>();
            services.AddScoped<IStudentSubmissionAttachmentRepository, StudentSubmissionAttachmentRepository>();
            services.AddScoped<IClassResourceRepository, ClassResourceRepository>();
            services.AddScoped<ITeacherRepository, TeacherRepository>();
            services.AddScoped<ITeacherDisciplineRoleRepository, TeacherDisciplineRoleRepository>();
            services.AddScoped<ITeacherOccupationRepository, TeacherOccupationRepository>();
            services.AddScoped<ITopicRepository, TopicRepository>();
            services.AddScoped<IUniversityOrganizationRepository, UniversityOrganizationRepository>();

            // UoW
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            // Storage
            services.AddOptions<StorageSettings>();
			services.AddSingleton<InfrastructureLayer.Services.Interfaces.IFileStorageService, LocalFileStorageService>();
			
			// Export services
			services.AddScoped<InfrastructureLayer.Services.Interfaces.ICsvExportService, InfrastructureLayer.Services.Implementation.CsvExportService>();

			// Domain services
			services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
			services.AddScoped<ICurriculumPlanningService, CurriculumPlanningService>();
			services.AddScoped<IStudentSubmissionService, StudentSubmissionService>();
			services.AddScoped<IStudentAssessmentService, StudentAssessmentService>();
			services.AddScoped<IStudentDirectoryService, StudentDirectoryService>();
			services.AddScoped<IDisciplineContentService, DisciplineContentService>();
			services.AddScoped<IDisciplineCatalogService, DisciplineCatalogService>();
			services.AddScoped<IEnrollmentService, EnrollmentService>();
			services.AddScoped<ITeacherDisciplineService, TeacherDisciplineService>();
			services.AddScoped<ITeacherOrganizationService, TeacherOrganizationService>();
			services.AddScoped<ITeacherRosterService, TeacherRosterService>();
			services.AddScoped<IUniversityOrganizationService, UniversityOrganizationService>();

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


