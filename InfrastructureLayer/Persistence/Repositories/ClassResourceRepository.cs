using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;

namespace InfrastructureLayer.Persistence.Repositories;

public class ClassResourceRepository : RepositoryBase<ClassResource>, IClassResourceRepository
{
    public ClassResourceRepository(ApplicationDbContext context)
        : base(context)
    {
    }
}

