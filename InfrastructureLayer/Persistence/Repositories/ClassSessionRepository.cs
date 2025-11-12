using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;

namespace InfrastructureLayer.Persistence.Repositories;

public class ClassSessionRepository : RepositoryBase<ClassSession>, IClassSessionRepository
{
    public ClassSessionRepository(ApplicationDbContext context)
        : base(context)
    {
    }
}

