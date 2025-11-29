namespace ApplicationLayer.Interfaces;

public interface IIdentityQueryService
{
    Task<Dictionary<int, string>> GetLinkedStudentUserIdsAsync(IReadOnlyList<int> studentIds, CancellationToken cancellationToken = default);
    Task<string?> GetLinkedStudentUserIdAsync(int studentId, CancellationToken cancellationToken = default);
    Task<Dictionary<int, string>> GetLinkedTeacherUserIdsAsync(IReadOnlyList<int> teacherIds, CancellationToken cancellationToken = default);
    Task<string?> GetLinkedTeacherUserIdAsync(int teacherId, CancellationToken cancellationToken = default);
}

