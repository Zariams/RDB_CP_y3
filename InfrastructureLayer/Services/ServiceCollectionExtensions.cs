using ApplicationLayer.Interfaces;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;
using InfrastructureLayer.Persistence.Repositories;
using InfrastructureLayer.Persistence.UnitOfWork;
using InfrastructureLayer.Services.Implementation;
using InfrastructureLayer.Services.Interfaces;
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
			services.AddSingleton<IFileStorageService, LocalFileStorageService>();

			// Export services
			services.AddScoped<ICsvExportService, CsvExportService>();
			services.AddScoped<IXlsExportService, XlsExportService>();

			// Identity query service
			services.AddScoped<IIdentityQueryService, IdentityQueryService>();

			// Domain event dispatcher
			services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

			// Domain services constructed with UnitOfWork repositories to ensure shared DbContext and SaveChanges boundary
			services.AddScoped<IDisciplineContentService>(sp =>
			{
				var uow = sp.GetRequiredService<IUnitOfWork>();
				var dispatcher = sp.GetRequiredService<IDomainEventDispatcher>();
				return new DisciplineContentService(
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
				return new StudentAssessmentService(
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
				return new StudentSubmissionService(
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
				return new TeacherDisciplineService(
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
				return new TeacherOrganizationService(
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

            return services;
        }
    }
}


