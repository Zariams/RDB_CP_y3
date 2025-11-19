using ApplicationLayer.DTOs.Admin;

namespace ApplicationLayer.Interfaces.Admin;

public interface IAdminOperationsService
{
    Task RunSemesterRolloverAsync(RolloverCommand command, CancellationToken ct = default);
    Task RecalculateRatingsAsync(RecalculateRatingsCommand command, CancellationToken ct = default);
}

