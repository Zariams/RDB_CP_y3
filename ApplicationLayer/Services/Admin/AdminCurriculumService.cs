using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using Microsoft.Extensions.Logging;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminCurriculumService : IAdminCurriculumService
{
    private readonly IUnitOfWork _uow;
    private readonly ICurriculumPlanningService _curriculumPlanningService;
    private readonly ILogger<AdminCurriculumService> _logger;

    public AdminCurriculumService(
        IUnitOfWork uow,
        ICurriculumPlanningService curriculumPlanningService,
        ILogger<AdminCurriculumService> logger)
    {
        _uow = uow;
        _curriculumPlanningService = curriculumPlanningService;
        _logger = logger;
    }

    public async Task<int> CreateCurriculumPlanAsync(CreateCurriculumPlanCommand command, CancellationToken ct = default)
    {
        var request = new CurriculumPlanCreateRequest(
            command.Name,
            CurriculumPlanType.From(command.Type),
            command.ParentId,
            command.SpecialityId,
            command.DisciplineId,
            command.EnrollYear,
            command.PlannedHours);

        var plan = await _curriculumPlanningService.CreateNodeAsync(request, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Created curriculum plan {PlanId} ({Name})", plan.Id, command.Name);
        return plan.Id;
    }

    public async Task UpdateCurriculumPlanAsync(UpdateCurriculumPlanCommand command, CancellationToken ct = default)
    {
        var request = new CurriculumPlanUpdateRequest(
            command.Name,
            command.DisciplineId,
            null, // SpecialityId not in UpdateCurriculumPlanCommand
            command.PlannedHours);

        await _curriculumPlanningService.UpdateNodeAsync(command.Id, request, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Updated curriculum plan {PlanId}", command.Id);
    }

    public async Task DeleteCurriculumPlanAsync(int curriculumPlanId, CancellationToken ct = default)
    {
        await _curriculumPlanningService.RemoveNodeAsync(curriculumPlanId, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Deleted curriculum plan {PlanId}", curriculumPlanId);
    }

    public async Task<int> CreateCurriculumPlanNodeAsync(CreateCurriculumNodeCommand command, CancellationToken ct = default)
    {
        // This is a duplicate of CreateCurriculumPlanAsync - delegate to it
        var createCommand = new CreateCurriculumPlanCommand(
            command.Name,
            command.ParentId,
            command.Type,
            command.SpecialityId,
            command.PlannedHours,
            command.DisciplineId,
            command.EnrollYear);

        return await CreateCurriculumPlanAsync(createCommand, ct);
    }

    public async Task UpdateCurriculumPlanNodeAsync(UpdateCurriculumNodeCommand command, CancellationToken ct = default)
    {
        // This is a duplicate of UpdateCurriculumPlanAsync - delegate to it
        var updateCommand = new UpdateCurriculumPlanCommand(
            command.Id,
            command.Name,
            command.ParentId,
            command.PlannedHours,
            command.DisciplineId);

        await UpdateCurriculumPlanAsync(updateCommand, ct);
    }

    public async Task DeleteCurriculumPlanNodeAsync(int nodeId, CancellationToken ct = default)
    {
        // This is a duplicate of DeleteCurriculumPlanAsync - delegate to it
        await DeleteCurriculumPlanAsync(nodeId, ct);
    }
}
