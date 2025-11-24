using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureLayer.Persistence.Repositories;

public class StudentSubmissionRepository : RepositoryBase<StudentSubmission>, IStudentSubmissionRepository
{
    public StudentSubmissionRepository(ApplicationDbContext context)
        : base(context)
    {
    }

    public override IQueryable<StudentSubmission> Query()
    {
        return DbSet
            .Include(s => s.Class)
                .ThenInclude(c => c!.Discipline)
            .Include(s => s.Class)
                .ThenInclude(c => c!.Topic)
                    .ThenInclude(t => t!.Discipline)
            .Include(s => s.Student)
            .Include(s => s.Attachments)
            .Include(s => s.ClassMarks)
                .ThenInclude(m => m.Teacher)
            .AsQueryable();
    }
}

