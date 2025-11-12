using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;

namespace InfrastructureLayer.Persistence.Repositories;

public class TeacherDisciplineRoleRepository : RepositoryBase<TeacherDisciplineRole>, ITeacherDisciplineRoleRepository
{
    public TeacherDisciplineRoleRepository(ApplicationDbContext context)
        : base(context)
    {
    }
}

