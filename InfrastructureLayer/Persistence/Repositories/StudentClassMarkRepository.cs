using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;

namespace InfrastructureLayer.Persistence.Repositories;

public class StudentClassMarkRepository : RepositoryBase<StudentClassMark>, IStudentClassMarkRepository
{
    public StudentClassMarkRepository(ApplicationDbContext context)
        : base(context)
    {
    }
}

