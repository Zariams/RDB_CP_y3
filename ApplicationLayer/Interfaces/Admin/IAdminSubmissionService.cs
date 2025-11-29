using ApplicationLayer.DTOs.Admin;

namespace ApplicationLayer.Interfaces.Admin;

public interface IAdminSubmissionService
{
    Task RemoveSubmissionAsync(int submissionId, string reason, CancellationToken ct = default);
    Task UpdateSubmissionMetadataAsync(UpdateSubmissionMetadataCommand command, CancellationToken ct = default);

    // Read operations
    Task<PagedResult<SubmissionDto>> GetSubmissionsAsync(SubmissionQuery? query, CancellationToken ct = default);
    Task<SubmissionDetailDto?> GetSubmissionByIdAsync(int submissionId, CancellationToken ct = default);
}

