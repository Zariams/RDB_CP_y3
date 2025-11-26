using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureLayer.Persistence.Repositories;

public class StudentClassMarkRepository : RepositoryBase<StudentClassMark>, IStudentClassMarkRepository
{
    public StudentClassMarkRepository(ApplicationDbContext context)
        : base(context)
    {
    }

    public async Task<StudentClassMark?> GetAsync(int studentId, int classId, byte tryNumber, CancellationToken cancellationToken = default) =>
        await DbSet.FindAsync(new object[] { studentId, classId, tryNumber }, cancellationToken);

    public async Task<IReadOnlyList<StudentClassMark>> GetByStudentAsync(int studentId, CancellationToken cancellationToken = default) =>
        await DbSet.AsNoTracking()
            .Include(mark => mark.Class)
                .ThenInclude(c => c!.Discipline)
            .Include(mark => mark.Class)
                .ThenInclude(c => c!.Topic)
                    .ThenInclude(t => t!.Discipline)
            .Where(mark => mark.StudentId == studentId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<StudentClassMark>> GetByStudentAndClassAsync(int studentId, int classId, CancellationToken cancellationToken = default) =>
        await DbSet.AsNoTracking()
            .Include(mark => mark.Class)
                .ThenInclude(c => c!.Discipline)
            .Include(mark => mark.Class)
                .ThenInclude(c => c!.Topic)
                    .ThenInclude(t => t!.Discipline)
            .Where(mark => mark.StudentId == studentId && mark.ClassId == classId)
            .ToListAsync(cancellationToken);

    public async Task<byte> GetNextTryNumberAsync(int studentId, int classId, CancellationToken cancellationToken = default)
    {
        var maxTry = await DbSet
            .Where(mark => mark.StudentId == studentId && mark.ClassId == classId)
            .MaxAsync(mark => (int?)mark.TryNumber, cancellationToken);

        var nextTry = (maxTry ?? 0) + 1;
        return nextTry > byte.MaxValue
            ? byte.MaxValue
            : (byte)nextTry;
    }
}

