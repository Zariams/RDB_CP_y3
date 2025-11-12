using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;

namespace InfrastructureLayer.Persistence.Repositories;

public class TeacherOccupationRepository : RepositoryBase<TeacherOccupation>, ITeacherOccupationRepository
{
    public TeacherOccupationRepository(ApplicationDbContext context)
        : base(context)
    {
    }
}

