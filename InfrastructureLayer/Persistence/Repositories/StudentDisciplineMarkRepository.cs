using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureLayer.Persistence.Repositories;

public class StudentDisciplineMarkRepository : RepositoryBase<StudentDisciplineMark>, IStudentDisciplineMarkRepository
{
    public StudentDisciplineMarkRepository(ApplicationDbContext context)
        : base(context)
    {
    }

    public async Task<IReadOnlyList<StudentDisciplineMark>> GetByStudentAsync(int studentId, CancellationToken cancellationToken = default) =>
        await DbSet.AsNoTracking()
            .Include(mark => mark.Discipline)
            .Where(mark => mark.StudentId == studentId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<StudentDisciplineMark>> GetByStudentAndDisciplineAsync(int studentId, int disciplineId, CancellationToken cancellationToken = default) =>
        await DbSet.AsNoTracking()
            .Include(mark => mark.Discipline)
            .Where(mark => mark.StudentId == studentId && mark.DisciplineId == disciplineId)
            .ToListAsync(cancellationToken);

    public async Task<StudentDisciplineMark?> GetAsync(int studentId, int disciplineId, byte tryNumber, CancellationToken cancellationToken = default) =>
        await DbSet.FindAsync(new object[] { studentId, disciplineId, tryNumber }, cancellationToken);

    public async Task<byte> GetNextTryNumberAsync(int studentId, int disciplineId, CancellationToken cancellationToken = default)
    {
        var maxTry = await DbSet
            .Where(mark => mark.StudentId == studentId && mark.DisciplineId == disciplineId)
            .MaxAsync(mark => (int?)mark.TryNumber, cancellationToken);

        var nextTry = (maxTry ?? 0) + 1;
        return nextTry > byte.MaxValue
            ? byte.MaxValue
            : (byte)nextTry;
    }
}

