using DomainLayer.Entities;
using InfrastructureLayer.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace InfrastructureLayer.Persistence.DbContexts;

public class ApplicationDbContext : DbContext
{
    private readonly string _encryptionKey;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        IOptions<DatabaseSettings>? databaseSettings = null)
        : base(options)
    {
        _encryptionKey = databaseSettings?.Value?.EncryptionKey ?? string.Empty;
    }

    public DbSet<ClassSession> Classes => Set<ClassSession>();
    public DbSet<CurriculumPlan> CurriculumPlans => Set<CurriculumPlan>();
    public DbSet<Discipline> Disciplines => Set<Discipline>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudentClassMark> StudentClassMarks => Set<StudentClassMark>();
    public DbSet<StudentClassMarkLog> StudentClassMarkLogs => Set<StudentClassMarkLog>();
    public DbSet<StudentDisciplineMark> StudentDisciplineMarks => Set<StudentDisciplineMark>();
    public DbSet<StudentDisciplineMarkLog> StudentDisciplineMarkLogs => Set<StudentDisciplineMarkLog>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<TeacherDisciplineRole> TeacherDisciplineRoles => Set<TeacherDisciplineRole>();
    public DbSet<TeacherOccupation> TeacherOccupations => Set<TeacherOccupation>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<UniversityOrganization> UniversityOrganizations => Set<UniversityOrganization>();
    public DbSet<ClassResource> ClassResources => Set<ClassResource>();
    public DbSet<StudentSubmission> StudentSubmissions => Set<StudentSubmission>();
    public DbSet<StudentSubmissionAttachment> StudentSubmissionAttachments => Set<StudentSubmissionAttachment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        if (!string.IsNullOrWhiteSpace(_encryptionKey))
        {
            modelBuilder.Model.SetAnnotation("EncryptionKey", _encryptionKey);
        }

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}

