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

    // Override read methods to use raw SQL with MySQL's AES_DECRYPT for StudentInitials
    // This follows the same pattern as StudentRepository - decrypt in SQL since there's no ValueConverter
    public override async Task<IReadOnlyList<StudentDisciplineMark>> ListAsync(CancellationToken cancellationToken = default)
    {
        var sql = @"
            SELECT 
                StudentId,
                DisciplineId,
                MarkHundred,
                MarkNational,
                TryNumber,
                EvaluationDate,
                TeacherId,
                CAST(AES_DECRYPT(StudentInitials, fn_get_enc_key()) AS CHAR(200)) AS StudentInitials,
                IsBestTry
            FROM studentdisciplinemark";

        return await Context.Set<StudentDisciplineMark>()
            .FromSqlRaw(sql)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public override async Task<IReadOnlyList<StudentDisciplineMark>> ListAsync(System.Linq.Expressions.Expression<Func<StudentDisciplineMark, bool>> predicate, CancellationToken cancellationToken = default)
    {
        // For filtered queries, load all and filter in memory (not ideal for large datasets)
        // TODO: Consider implementing specific filtered methods with SQL WHERE clauses
        var allMarks = await ListAsync(cancellationToken);
        var compiledPredicate = predicate.Compile();
        return allMarks.Where(compiledPredicate).ToList();
    }

    public async Task<IReadOnlyList<StudentDisciplineMark>> GetByStudentAsync(int studentId, CancellationToken cancellationToken = default)
    {
        var sql = @"
            SELECT 
                sdm.StudentId,
                sdm.DisciplineId,
                sdm.MarkHundred,
                sdm.MarkNational,
                sdm.TryNumber,
                sdm.EvaluationDate,
                sdm.TeacherId,
                CAST(AES_DECRYPT(sdm.StudentInitials, fn_get_enc_key()) AS CHAR(200)) AS StudentInitials,
                sdm.IsBestTry
            FROM studentdisciplinemark sdm
            WHERE sdm.StudentId = {0}";

        return await Context.Set<StudentDisciplineMark>()
            .FromSqlRaw(sql, studentId)
            .AsNoTracking()
            .Include(mark => mark.Discipline)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StudentDisciplineMark>> GetByStudentAndDisciplineAsync(int studentId, int disciplineId, CancellationToken cancellationToken = default)
    {
        var sql = @"
            SELECT 
                sdm.StudentId,
                sdm.DisciplineId,
                sdm.MarkHundred,
                sdm.MarkNational,
                sdm.TryNumber,
                sdm.EvaluationDate,
                sdm.TeacherId,
                CAST(AES_DECRYPT(sdm.StudentInitials, fn_get_enc_key()) AS CHAR(200)) AS StudentInitials,
                sdm.IsBestTry
            FROM studentdisciplinemark sdm
            WHERE sdm.StudentId = {0} AND sdm.DisciplineId = {1}";

        return await Context.Set<StudentDisciplineMark>()
            .FromSqlRaw(sql, studentId, disciplineId)
            .AsNoTracking()
            .Include(mark => mark.Discipline)
            .ToListAsync(cancellationToken);
    }

    public async Task<StudentDisciplineMark?> GetAsync(int studentId, int disciplineId, byte tryNumber, CancellationToken cancellationToken = default)
    {
        var sql = @"
            SELECT 
                StudentId,
                DisciplineId,
                MarkHundred,
                MarkNational,
                TryNumber,
                EvaluationDate,
                TeacherId,
                CAST(AES_DECRYPT(StudentInitials, fn_get_enc_key()) AS CHAR(200)) AS StudentInitials,
                IsBestTry
            FROM studentdisciplinemark
            WHERE StudentId = {0} AND DisciplineId = {1} AND TryNumber = {2}
            LIMIT 1";

        return await Context.Set<StudentDisciplineMark>()
            .FromSqlRaw(sql, studentId, disciplineId, tryNumber)
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);
    }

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

    public override IQueryable<StudentDisciplineMark> Query()
    {
        // For Query(), we can't easily use raw SQL with LINQ composition
        // Return a query that will use the base implementation
        // Note: This may still have decryption issues, but allows LINQ composition
        // For best results, use ListAsync() and filter in memory, or implement specific query methods
        return base.Query();
    }

    public override IQueryable<StudentDisciplineMark> Query(System.Linq.Expressions.Expression<Func<StudentDisciplineMark, bool>> predicate)
    {
        // Same limitation as Query() - use ListAsync with predicate for reliable results
        return base.Query(predicate);
    }

    // Write operations (Add, Update, Remove) work fine with ValueConverter encryption
    // No need to override them
}

