using DomainLayer.Interfaces.Repositories;

namespace DomainLayer.Interfaces;

public interface IUnitOfWork : IAsyncDisposable
{
    ICurriculumPlanRepository CurriculumPlans { get; }
    IClassSessionRepository ClassSessions { get; }
    IDisciplineRepository Disciplines { get; }
    IStudentRepository Students { get; }
    IStudentClassMarkRepository StudentClassMarks { get; }
    IStudentDisciplineMarkRepository StudentDisciplineMarks { get; }
    IStudentSubmissionRepository StudentSubmissions { get; }
    IStudentSubmissionAttachmentRepository StudentSubmissionAttachments { get; }
    IClassResourceRepository ClassResources { get; }
    ITeacherRepository Teachers { get; }
    ITeacherDisciplineRoleRepository TeacherDisciplineRoles { get; }
    ITeacherOccupationRepository TeacherOccupations { get; }
    ITopicRepository Topics { get; }
    IUniversityOrganizationRepository UniversityOrganizations { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

