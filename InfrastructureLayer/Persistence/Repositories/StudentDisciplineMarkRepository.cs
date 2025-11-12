using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;

namespace InfrastructureLayer.Persistence.Repositories;

public class StudentDisciplineMarkRepository : RepositoryBase<StudentDisciplineMark>, IStudentDisciplineMarkRepository
{
    public StudentDisciplineMarkRepository(ApplicationDbContext context)
        : base(context)
    {
    }
}

