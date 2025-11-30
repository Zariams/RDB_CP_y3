using DomainLayer.ValueObjects;

namespace DomainLayer.Interfaces.Services;

public interface IAdminSubmissionService
{
    Task<IReadOnlyList<AdminSubmissionEntry>> SearchSubmissionsAsync(
        int? studentId,
        int? classId,
        int? disciplineId,
        string? submissionType,
        bool? isGraded,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);

    Task<AdminSubmissionDetail?> GetSubmissionDetailAsync(
        int submissionId,
        CancellationToken cancellationToken = default);
}


