using ApplicationLayer.DTOs.Admin;

namespace ApplicationLayer.Interfaces.Admin;

public interface IAdminCurriculumService
{
    Task<int> CreateCurriculumPlanAsync(CreateCurriculumPlanCommand command, CancellationToken ct = default);
    Task UpdateCurriculumPlanAsync(UpdateCurriculumPlanCommand command, CancellationToken ct = default);
    Task DeleteCurriculumPlanAsync(int curriculumPlanId, CancellationToken ct = default);

    Task<int> CreateCurriculumPlanNodeAsync(CreateCurriculumNodeCommand command, CancellationToken ct = default);
    Task UpdateCurriculumPlanNodeAsync(UpdateCurriculumNodeCommand command, CancellationToken ct = default);
    Task DeleteCurriculumPlanNodeAsync(int nodeId, CancellationToken ct = default);
}

