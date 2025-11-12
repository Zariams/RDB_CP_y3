using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;
using InfrastructureLayer.Persistence.Repositories;

namespace InfrastructureLayer.Persistence.UnitOfWork;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
        CurriculumPlans = new CurriculumPlanRepository(_context);
        ClassSessions = new ClassSessionRepository(_context);
        Disciplines = new DisciplineRepository(_context);
        Students = new StudentRepository(_context);
        StudentClassMarks = new StudentClassMarkRepository(_context);
        StudentDisciplineMarks = new StudentDisciplineMarkRepository(_context);
        StudentSubmissions = new StudentSubmissionRepository(_context);
        StudentSubmissionAttachments = new StudentSubmissionAttachmentRepository(_context);
        ClassResources = new ClassResourceRepository(_context);
        Teachers = new TeacherRepository(_context);
        TeacherDisciplineRoles = new TeacherDisciplineRoleRepository(_context);
        TeacherOccupations = new TeacherOccupationRepository(_context);
        Topics = new TopicRepository(_context);
        UniversityOrganizations = new UniversityOrganizationRepository(_context);
    }

    public ICurriculumPlanRepository CurriculumPlans { get; }
    public IClassSessionRepository ClassSessions { get; }
    public IDisciplineRepository Disciplines { get; }
    public IStudentRepository Students { get; }
    public IStudentClassMarkRepository StudentClassMarks { get; }
    public IStudentDisciplineMarkRepository StudentDisciplineMarks { get; }
    public IStudentSubmissionRepository StudentSubmissions { get; }
    public IStudentSubmissionAttachmentRepository StudentSubmissionAttachments { get; }
    public IClassResourceRepository ClassResources { get; }
    public ITeacherRepository Teachers { get; }
    public ITeacherDisciplineRoleRepository TeacherDisciplineRoles { get; }
    public ITeacherOccupationRepository TeacherOccupations { get; }
    public ITopicRepository Topics { get; }
    public IUniversityOrganizationRepository UniversityOrganizations { get; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);

    public async ValueTask DisposeAsync() =>
        await _context.DisposeAsync();
}

