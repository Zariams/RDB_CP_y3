using ApplicationLayer.Interfaces;
using ApplicationLayer.Interfaces.Infrastructure;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;
using InfrastructureLayer.Persistence.Repositories;
using InfrastructureLayer.Persistence.UnitOfWork;
using InfrastructureLayer.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using DomainLayer.Interfaces.Services;
using DomainLayer.Services;

namespace InfrastructureLayer.Services
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddInfrastructurePersistenceServices(this IServiceCollection services)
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
			services.AddSingleton<ApplicationLayer.Interfaces.Infrastructure.IFileStorageService, InfrastructureLayer.Services.LocalFileStorageService>();

			// Export services
			services.AddScoped<ApplicationLayer.Interfaces.Infrastructure.ICsvExportService, InfrastructureLayer.Services.CsvExportService>();
			services.AddScoped<ApplicationLayer.Interfaces.Infrastructure.IXlsExportService, InfrastructureLayer.Services.XlsExportService>();

			// Identity query service
			services.AddScoped<IIdentityQueryService, IdentityQueryService>();

			// Domain event dispatcher
			services.AddScoped<IDomainEventDispatcher, InfrastructureLayer.Services.DomainEventDispatcher>();

			// Domain services constructed with UnitOfWork repositories to ensure shared DbContext and SaveChanges boundary
			services.AddScoped<IDisciplineContentService>(sp =>
			{
				var uow = sp.GetRequiredService<IUnitOfWork>();
				var dispatcher = sp.GetRequiredService<IDomainEventDispatcher>();
				return new DomainLayer.Services.DisciplineContentService(
					uow.Disciplines,
					uow.Topics,
					uow.ClassSessions,
					uow.ClassResources,
					uow.Teachers,
					uow.StudentClassMarks,
					dispatcher);
			});
			services.AddScoped<IStudentAssessmentService>(sp =>
			{
				var uow = sp.GetRequiredService<IUnitOfWork>();
				var dispatcher = sp.GetRequiredService<IDomainEventDispatcher>();
				return new DomainLayer.Services.StudentAssessmentService(
					uow.Students,
					uow.ClassSessions,
					uow.StudentClassMarks,
					uow.StudentDisciplineMarks,
					uow.CurriculumPlans,
					uow.StudentSubmissions,
					uow.UniversityOrganizations,
					dispatcher);
			});
			services.AddScoped<IStudentSubmissionService>(sp =>
			{
				var uow = sp.GetRequiredService<IUnitOfWork>();
				var dispatcher = sp.GetRequiredService<IDomainEventDispatcher>();
				return new DomainLayer.Services.StudentSubmissionService(
					uow.Students,
					uow.ClassSessions,
					uow.StudentSubmissions,
					uow.StudentSubmissionAttachments,
					uow.CurriculumPlans,
					dispatcher);
			});
			services.AddScoped<ITeacherDisciplineService>(sp =>
			{
				var uow = sp.GetRequiredService<IUnitOfWork>();
				var dispatcher = sp.GetRequiredService<IDomainEventDispatcher>();
				return new DomainLayer.Services.TeacherDisciplineService(
					uow.TeacherDisciplineRoles,
					uow.Teachers,
					uow.Disciplines,
					uow.CurriculumPlans,
					uow.StudentDisciplineMarks,
					uow.StudentClassMarks,
					uow.ClassSessions,
					dispatcher);
			});
			services.AddScoped<ITeacherOrganizationService>(sp =>
			{
				var uow = sp.GetRequiredService<IUnitOfWork>();
				var dispatcher = sp.GetRequiredService<IDomainEventDispatcher>();
				return new DomainLayer.Services.TeacherOrganizationService(
					uow.TeacherOccupations,
					uow.Teachers,
					uow.UniversityOrganizations,
					dispatcher);
			});
			services.AddScoped<DomainLayer.Interfaces.Services.IAdminDirectoryService>(sp =>
			{
				var uow = sp.GetRequiredService<IUnitOfWork>();
				return new DomainLayer.Services.AdminDirectoryService(
					uow.Students,
					uow.Teachers,
					uow.TeacherDisciplineRoles,
					uow.Disciplines,
					uow.UniversityOrganizations);
			});
			services.AddScoped<DomainLayer.Interfaces.Services.IAdminSubmissionService>(sp =>
			{
				var uow = sp.GetRequiredService<IUnitOfWork>();
				return new DomainLayer.Services.AdminSubmissionService(
					uow.StudentSubmissions,
					uow.Students,
					uow.StudentClassMarks,
					uow.ClassSessions,
					uow.Topics,
					uow.Disciplines,
					uow.StudentSubmissionAttachments);
			});
			services.AddScoped<DomainLayer.Interfaces.Services.IMarkHistoryService>(sp =>
			{
				var dbContext = sp.GetRequiredService<ApplicationDbContext>();
				var uow = sp.GetRequiredService<IUnitOfWork>();
				return new MarkHistoryService(
					dbContext,
					uow.Students,
					uow.ClassSessions,
					uow.Disciplines,
					uow.Teachers);
			});
			services.AddScoped<DomainLayer.Interfaces.Services.IAdminMarksQueryService>(sp =>
			{
				var uow = sp.GetRequiredService<IUnitOfWork>();
				return new DomainLayer.Services.AdminMarksQueryService(
					uow.StudentClassMarks,
					uow.StudentDisciplineMarks,
					uow.Students,
					uow.ClassSessions,
					uow.Disciplines,
					uow.Teachers,
					uow.Topics);
			});
			services.AddScoped<ICurriculumPlanningService>(sp =>
			{
				var uow = sp.GetRequiredService<IUnitOfWork>();
				var dispatcher = sp.GetRequiredService<IDomainEventDispatcher>();
				return new DomainLayer.Services.CurriculumPlanningService(
					uow.CurriculumPlans,
					uow.Disciplines,
					uow.UniversityOrganizations,
					dispatcher);
			});
			services.AddScoped<IStudentDirectoryService>(sp =>
			{
				var uow = sp.GetRequiredService<IUnitOfWork>();
				return new DomainLayer.Services.StudentDirectoryService(
					uow.Students,
					uow.UniversityOrganizations,
					uow.CurriculumPlans);
			});
			services.AddScoped<IDisciplineCatalogService>(sp =>
			{
				var uow = sp.GetRequiredService<IUnitOfWork>();
				var dispatcher = sp.GetRequiredService<IDomainEventDispatcher>();
				return new DomainLayer.Services.DisciplineCatalogService(
					uow.Disciplines,
					uow.CurriculumPlans,
					uow.Students,
					uow.Topics,
					uow.ClassSessions,
					uow.StudentDisciplineMarks,
					uow.TeacherDisciplineRoles,
					dispatcher);
			});
			services.AddScoped<IEnrollmentService>(sp =>
			{
				var uow = sp.GetRequiredService<IUnitOfWork>();
				var dispatcher = sp.GetRequiredService<IDomainEventDispatcher>();
				return new EnrollmentService(
					uow.Students,
					uow.UniversityOrganizations,
					dispatcher);
			});
			services.AddScoped<ITeacherRosterService>(sp =>
			{
				var uow = sp.GetRequiredService<IUnitOfWork>();
				var dispatcher = sp.GetRequiredService<IDomainEventDispatcher>();
				return new DomainLayer.Services.TeacherRosterService(
					uow.Teachers,
					uow.TeacherDisciplineRoles,
					uow.TeacherOccupations,
					uow.StudentClassMarks,
					uow.StudentDisciplineMarks,
					dispatcher);
			});
			services.AddScoped<IUniversityOrganizationService>(sp =>
			{
				var uow = sp.GetRequiredService<IUnitOfWork>();
				var dispatcher = sp.GetRequiredService<IDomainEventDispatcher>();
				return new DomainLayer.Services.UniversityOrganizationService(
					uow.UniversityOrganizations,
					uow.Students,
					uow.CurriculumPlans,
					uow.TeacherOccupations,
					dispatcher);
			});

            return services;
        }
    }
}


