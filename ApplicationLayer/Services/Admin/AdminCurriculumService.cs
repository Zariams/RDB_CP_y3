using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Entities;
using DomainLayer.Events;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using Microsoft.Extensions.Logging;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminCurriculumService : IAdminCurriculumService
{
    private readonly IUnitOfWork _uow;
    private readonly IDomainEventDispatcher _eventDispatcher;
    private readonly ILogger<AdminCurriculumService> _logger;

    public AdminCurriculumService(
        IUnitOfWork uow,
        IDomainEventDispatcher eventDispatcher,
        ILogger<AdminCurriculumService> logger)
    {
        _uow = uow;
        _eventDispatcher = eventDispatcher;
        _logger = logger;
    }

    public async Task<int> CreateCurriculumPlanAsync(CreateCurriculumPlanCommand command, CancellationToken ct = default)
    {
        var planType = CurriculumPlanType.From(command.Type);
        var plan = new CurriculumPlan
        {
            Name = command.Name,
            ParentId = command.ParentId,
            Type = planType,
            SpecialityId = command.SpecialityId,
            PlannedHours = command.PlannedHours,
            DisciplineId = command.DisciplineId,
            EnrollYear = command.EnrollYear
        };

        await _uow.CurriculumPlans.AddAsync(plan, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new CurriculumPlanNodeCreatedEvent(plan, DateTime.UtcNow), ct);

        _logger.LogInformation("Created curriculum plan {PlanId} ({Name})", plan.Id, command.Name);
        return plan.Id;
    }

    public async Task UpdateCurriculumPlanAsync(UpdateCurriculumPlanCommand command, CancellationToken ct = default)
    {
        var plan = await _uow.CurriculumPlans.GetByIdAsync(command.Id, ct);
        if (plan == null)
            throw new InvalidOperationException($"Curriculum plan with ID {command.Id} not found.");

        plan.Name = command.Name;
        plan.ParentId = command.ParentId;
        plan.PlannedHours = command.PlannedHours;
        plan.DisciplineId = command.DisciplineId;

        await _uow.CurriculumPlans.UpdateAsync(plan, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new CurriculumPlanNodeUpdatedEvent(plan, DateTime.UtcNow), ct);

        _logger.LogInformation("Updated curriculum plan {PlanId}", command.Id);
    }

    public async Task DeleteCurriculumPlanAsync(int curriculumPlanId, CancellationToken ct = default)
    {
        var plan = await _uow.CurriculumPlans.GetByIdAsync(curriculumPlanId, ct);
        if (plan == null)
            throw new InvalidOperationException($"Curriculum plan with ID {curriculumPlanId} not found.");

        await _uow.CurriculumPlans.RemoveAsync(plan, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new CurriculumPlanNodeDeletedEvent(curriculumPlanId, DateTime.UtcNow), ct);

        _logger.LogInformation("Deleted curriculum plan {PlanId}", curriculumPlanId);
    }

    public async Task<int> CreateCurriculumPlanNodeAsync(CreateCurriculumNodeCommand command, CancellationToken ct = default)
    {
        var planType = CurriculumPlanType.From(command.Type);
        var plan = new CurriculumPlan
        {
            Name = command.Name,
            ParentId = command.ParentId,
            Type = planType,
            SpecialityId = command.SpecialityId,
            PlannedHours = command.PlannedHours,
            DisciplineId = command.DisciplineId,
            EnrollYear = command.EnrollYear
        };

        await _uow.CurriculumPlans.AddAsync(plan, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new CurriculumPlanNodeCreatedEvent(plan, DateTime.UtcNow), ct);

        _logger.LogInformation("Created curriculum plan node {NodeId} ({Name})", plan.Id, command.Name);
        return plan.Id;
    }

    public async Task UpdateCurriculumPlanNodeAsync(UpdateCurriculumNodeCommand command, CancellationToken ct = default)
    {
        var plan = await _uow.CurriculumPlans.GetByIdAsync(command.Id, ct);
        if (plan == null)
            throw new InvalidOperationException($"Curriculum plan node with ID {command.Id} not found.");

        plan.Name = command.Name;
        plan.ParentId = command.ParentId;
        plan.PlannedHours = command.PlannedHours;
        plan.DisciplineId = command.DisciplineId;

        await _uow.CurriculumPlans.UpdateAsync(plan, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new CurriculumPlanNodeUpdatedEvent(plan, DateTime.UtcNow), ct);

        _logger.LogInformation("Updated curriculum plan node {NodeId}", command.Id);
    }

    public async Task DeleteCurriculumPlanNodeAsync(int nodeId, CancellationToken ct = default)
    {
        var plan = await _uow.CurriculumPlans.GetByIdAsync(nodeId, ct);
        if (plan == null)
            throw new InvalidOperationException($"Curriculum plan node with ID {nodeId} not found.");

        await _uow.CurriculumPlans.RemoveAsync(plan, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new CurriculumPlanNodeDeletedEvent(nodeId, DateTime.UtcNow), ct);

        _logger.LogInformation("Deleted curriculum plan node {NodeId}", nodeId);
    }
}

