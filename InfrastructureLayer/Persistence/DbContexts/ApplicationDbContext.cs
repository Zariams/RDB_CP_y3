using DomainLayer.Entities;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureLayer.Persistence.DbContexts;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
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
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}

