using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;

namespace InfrastructureLayer.Persistence.Repositories;

public class StudentSubmissionRepository : RepositoryBase<StudentSubmission>, IStudentSubmissionRepository
{
    public StudentSubmissionRepository(ApplicationDbContext context)
        : base(context)
    {
    }
}

