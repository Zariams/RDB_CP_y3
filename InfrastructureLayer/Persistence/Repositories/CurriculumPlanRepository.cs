using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;

namespace InfrastructureLayer.Persistence.Repositories;

public class CurriculumPlanRepository : RepositoryBase<CurriculumPlan>, ICurriculumPlanRepository
{
    public CurriculumPlanRepository(ApplicationDbContext context)
        : base(context)
    {
    }
}

