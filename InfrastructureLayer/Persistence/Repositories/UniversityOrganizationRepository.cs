using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;

namespace InfrastructureLayer.Persistence.Repositories;

public class UniversityOrganizationRepository : RepositoryBase<UniversityOrganization>, IUniversityOrganizationRepository
{
    public UniversityOrganizationRepository(ApplicationDbContext context)
        : base(context)
    {
    }
}

