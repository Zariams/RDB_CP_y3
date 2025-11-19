using ApplicationLayer.DTOs.Admin;

namespace ApplicationLayer.Interfaces.Admin;

public interface IAdminSubmissionService
{
    Task RemoveSubmissionAsync(int submissionId, string reason, CancellationToken ct = default);
    Task UpdateSubmissionMetadataAsync(UpdateSubmissionMetadataCommand command, CancellationToken ct = default);
}

