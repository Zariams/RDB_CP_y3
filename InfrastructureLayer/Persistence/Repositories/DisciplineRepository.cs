using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;

namespace InfrastructureLayer.Persistence.Repositories;

public class DisciplineRepository : RepositoryBase<Discipline>, IDisciplineRepository
{
    public DisciplineRepository(ApplicationDbContext context)
        : base(context)
    {
    }
}

