using System.Linq;
using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.DbContexts;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureLayer.Persistence.Repositories;

public class StudentRepository : RepositoryBase<Student>, IStudentRepository
{
    public StudentRepository(ApplicationDbContext context)
        : base(context)
    {
    }

    // Override read methods to use raw SQL with MySQL's AES_DECRYPT
    // This bypasses .NET decryption issues with MySQL's AES_ENCRYPT format
    public override async Task<Student?> GetByIdAsync(object id, CancellationToken cancellationToken = default)
    {
        var sql = @"
            SELECT 
                Id,
                CAST(AES_DECRYPT(FirstName, fn_get_enc_key()) AS CHAR(25)) AS FirstName,
                CAST(AES_DECRYPT(LastName, fn_get_enc_key()) AS CHAR(25)) AS LastName,
                CAST(AES_DECRYPT(MiddleName, fn_get_enc_key()) AS CHAR(25)) AS MiddleName,
                CAST(AES_DECRYPT(PhoneNumber, fn_get_enc_key()) AS CHAR(17)) AS PhoneNumber,
                CAST(AES_DECRYPT(Email, fn_get_enc_key()) AS CHAR(30)) AS Email,
                GroupId,
                CAST(AES_DECRYPT(StudentTicketNumber, fn_get_enc_key()) AS CHAR(20)) AS StudentTicketNumber,
                EnrollYear,
                AverageScore,
                ScoreCount,
                SpecialityId,
                Gender
            FROM student
            WHERE Id = {0}
            LIMIT 1";

        return await Context.Set<Student>()
            .FromSqlRaw(sql, id)
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);
    }

    public override async Task<IReadOnlyList<Student>> ListAsync(CancellationToken cancellationToken = default)
    {
        var sql = @"
            SELECT 
                Id,
                CAST(AES_DECRYPT(FirstName, fn_get_enc_key()) AS CHAR(25)) AS FirstName,
                CAST(AES_DECRYPT(LastName, fn_get_enc_key()) AS CHAR(25)) AS LastName,
                CAST(AES_DECRYPT(MiddleName, fn_get_enc_key()) AS CHAR(25)) AS MiddleName,
                CAST(AES_DECRYPT(PhoneNumber, fn_get_enc_key()) AS CHAR(17)) AS PhoneNumber,
                CAST(AES_DECRYPT(Email, fn_get_enc_key()) AS CHAR(30)) AS Email,
                GroupId,
                CAST(AES_DECRYPT(StudentTicketNumber, fn_get_enc_key()) AS CHAR(20)) AS StudentTicketNumber,
                EnrollYear,
                AverageScore,
                ScoreCount,
                SpecialityId,
                Gender
            FROM student";

        return await Context.Set<Student>()
            .FromSqlRaw(sql)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public override async Task<IReadOnlyList<Student>> ListAsync(System.Linq.Expressions.Expression<Func<Student, bool>> predicate, CancellationToken cancellationToken = default)
    {
        // For filtered queries, we need to use the base implementation but it will fail on decryption
        // For now, get all and filter in memory (not ideal for large datasets)
        // TODO: Consider implementing specific filtered methods with SQL WHERE clauses
        var allStudents = await ListAsync(cancellationToken);
        var compiledPredicate = predicate.Compile();
        return allStudents.Where(compiledPredicate).ToList();
    }

    public override IQueryable<Student> Query()
    {
        // For Query(), we can't easily use raw SQL with LINQ composition
        // Return a query that will use the base implementation
        // Note: This may still have decryption issues, but allows LINQ composition
        // For best results, use ListAsync() and filter in memory, or implement specific query methods
        return base.Query();
    }

    public override IQueryable<Student> Query(System.Linq.Expressions.Expression<Func<Student, bool>> predicate)
    {
        // Same limitation as Query() - use ListAsync with predicate for reliable results
        return base.Query(predicate);
    }

    // Write operations (Add, Update, Remove) work fine with ValueConverter encryption
    // No need to override them
}

