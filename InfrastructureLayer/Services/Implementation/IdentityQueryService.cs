
using ApplicationLayer.Interfaces;
using InfrastructureLayer.Persistence.DbContexts;
using Microsoft.EntityFrameworkCore;

namespace InfrastructureLayer.Services.Implementation;

public class IdentityQueryService : IIdentityQueryService
{
    private readonly ApplicationDbContext _dbContext;

    public IdentityQueryService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Dictionary<int, string>> GetLinkedStudentUserIdsAsync(IReadOnlyList<int> studentIds, CancellationToken cancellationToken = default)
    {
        if (studentIds.Count == 0)
        {
            return new Dictionary<int, string>();
        }

        try
        {
            var studentIdsParam = string.Join(",", studentIds);
            var linkedUsers = await _dbContext.Database
                .SqlQueryRaw<LinkedStudentUserResult>(
                    $"SELECT StudentId, Id as UserId FROM identity.AspNetUsers WHERE StudentId IN ({studentIdsParam})")
                .ToListAsync(cancellationToken);
            
            return linkedUsers
                .Where(u => u.StudentId.HasValue)
                .ToDictionary(u => u.StudentId!.Value, u => u.UserId);
        }
        catch
        {
            // If query fails (e.g., Identity DB not accessible), return empty dictionary
            return new Dictionary<int, string>();
        }
    }

    public async Task<string?> GetLinkedStudentUserIdAsync(int studentId, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _dbContext.Database
                .SqlQueryRaw<LinkedStudentUserResult>(
                    "SELECT StudentId, Id as UserId FROM identity.AspNetUsers WHERE StudentId = {0} LIMIT 1", studentId)
                .FirstOrDefaultAsync(cancellationToken);
            return result?.UserId;
        }
        catch
        {
            // If query fails, return null
            return null;
        }
    }

    public async Task<Dictionary<int, string>> GetLinkedTeacherUserIdsAsync(IReadOnlyList<int> teacherIds, CancellationToken cancellationToken = default)
    {
        if (teacherIds.Count == 0)
        {
            return new Dictionary<int, string>();
        }

        try
        {
            var teacherIdsParam = string.Join(",", teacherIds);
            var linkedUsers = await _dbContext.Database
                .SqlQueryRaw<LinkedTeacherUserResult>(
                    $"SELECT TeacherId, Id as UserId FROM identity.AspNetUsers WHERE TeacherId IN ({teacherIdsParam})")
                .ToListAsync(cancellationToken);
            
            return linkedUsers
                .Where(u => u.TeacherId.HasValue)
                .ToDictionary(u => u.TeacherId!.Value, u => u.UserId);
        }
        catch
        {
            // If query fails, return empty dictionary
            return new Dictionary<int, string>();
        }
    }

    public async Task<string?> GetLinkedTeacherUserIdAsync(int teacherId, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _dbContext.Database
                .SqlQueryRaw<LinkedTeacherUserResult>(
                    "SELECT TeacherId, Id as UserId FROM identity.AspNetUsers WHERE TeacherId = {0} LIMIT 1", teacherId)
                .FirstOrDefaultAsync(cancellationToken);
            return result?.UserId;
        }
        catch
        {
            // If query fails, return null
            return null;
        }
    }

    // Helper classes for query results
    private sealed class LinkedStudentUserResult
    {
        public int? StudentId { get; set; }
        public string UserId { get; set; } = string.Empty;
    }

    private sealed class LinkedTeacherUserResult
    {
        public int? TeacherId { get; set; }
        public string UserId { get; set; } = string.Empty;
    }
}

