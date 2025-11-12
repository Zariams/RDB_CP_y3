using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;

namespace InfrastructureLayer.Persistence.Repositories;

public class StudentSubmissionAttachmentRepository : RepositoryBase<StudentSubmissionAttachment>, IStudentSubmissionAttachmentRepository
{
    public StudentSubmissionAttachmentRepository(ApplicationDbContext context)
        : base(context)
    {
    }
}

