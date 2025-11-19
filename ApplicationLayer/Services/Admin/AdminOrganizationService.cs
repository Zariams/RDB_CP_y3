using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Entities;
using DomainLayer.Events;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminOrganizationService : IAdminOrganizationService
{
    private readonly IUnitOfWork _uow;
    private readonly IDomainEventDispatcher _eventDispatcher;
    private readonly IUniversityOrganizationService _orgService;
    private readonly ILogger<AdminOrganizationService> _logger;

    public AdminOrganizationService(
        IUnitOfWork uow,
        IDomainEventDispatcher eventDispatcher,
        IUniversityOrganizationService orgService,
        ILogger<AdminOrganizationService> logger)
    {
        _uow = uow;
        _eventDispatcher = eventDispatcher;
        _orgService = orgService;
        _logger = logger;
    }

    public async Task<int> CreateOrganizationUnitAsync(CreateOrganizationUnitCommand command, CancellationToken ct = default)
    {
        var orgType = UniversityOrganizationType.From(command.Type);
        var org = new UniversityOrganization
        {
            Name = command.Name,
            ParentId = command.ParentId,
            Type = orgType
        };

        await _uow.UniversityOrganizations.AddAsync(org, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new OrganizationStructureChangedEvent(org.Id, OrganizationChangeKind.Created, orgType, command.ParentId, DateTime.UtcNow), ct);

        _logger.LogInformation("Created organization unit {OrgId} ({Name})", org.Id, command.Name);
        return org.Id;
    }

    public async Task UpdateOrganizationUnitAsync(UpdateOrganizationUnitCommand command, CancellationToken ct = default)
    {
        var org = await _uow.UniversityOrganizations.GetByIdAsync(command.Id, ct);
        if (org == null)
            throw new InvalidOperationException($"Organization unit with ID {command.Id} not found.");

        org.Name = command.Name;
        org.ParentId = command.ParentId;

        await _uow.UniversityOrganizations.UpdateAsync(org, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new OrganizationStructureChangedEvent(org.Id, OrganizationChangeKind.Updated, org.Type, org.ParentId, DateTime.UtcNow), ct);

        _logger.LogInformation("Updated organization unit {OrgId}", command.Id);
    }

    public async Task DeleteOrganizationUnitAsync(int organizationUnitId, CancellationToken ct = default)
    {
        var org = await _uow.UniversityOrganizations.GetByIdAsync(organizationUnitId, ct);
        if (org == null)
            throw new InvalidOperationException($"Organization unit with ID {organizationUnitId} not found.");

        await _uow.UniversityOrganizations.RemoveAsync(org, ct);
        await _uow.SaveChangesAsync(ct);

        var orgType = org.Type;
        var parentId = org.ParentId;
        await _eventDispatcher.DispatchAsync(
            new OrganizationStructureChangedEvent(organizationUnitId, OrganizationChangeKind.Deleted, orgType, parentId, DateTime.UtcNow), ct);

        _logger.LogInformation("Deleted organization unit {OrgId}", organizationUnitId);
    }

    public async Task<int> AssignTeacherOccupationAsync(AssignTeacherOccupationCommand command, CancellationToken ct = default)
    {
        var teacher = await _uow.Teachers.GetByIdAsync(command.TeacherId, ct);
        if (teacher == null)
            throw new InvalidOperationException($"Teacher with ID {command.TeacherId} not found.");

        var org = await _uow.UniversityOrganizations.GetByIdAsync(command.OrganizationId, ct);
        if (org == null)
            throw new InvalidOperationException($"Organization with ID {command.OrganizationId} not found.");

        var occupationType = TeacherOccupationType.From(command.OccupationType);
        var occupation = new TeacherOccupation
        {
            TeacherId = command.TeacherId,
            OrganizationId = command.OrganizationId,
            OccupationType = occupationType,
            StartDate = command.StartDate,
            EndDate = command.EndDate
        };

        await _uow.TeacherOccupations.AddAsync(occupation, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new TeacherAssignedToOrganizationEvent(occupation, DateTime.UtcNow), ct);

        _logger.LogInformation("Assigned teacher {TeacherId} to organization {OrgId}", command.TeacherId, command.OrganizationId);
        return command.TeacherId;
    }

    public async Task UpdateTeacherOccupationAsync(UpdateTeacherOccupationCommand command, CancellationToken ct = default)
    {
        var occupation = await _uow.TeacherOccupations.Query()
            .FirstOrDefaultAsync(o => o.TeacherId == command.TeacherId && o.OrganizationId == command.OrganizationId, ct);

        if (occupation == null)
            throw new InvalidOperationException($"Teacher occupation not found.");

        var occupationType = TeacherOccupationType.From(command.OccupationType);
        occupation.OccupationType = occupationType;
        occupation.StartDate = command.StartDate;
        occupation.EndDate = command.EndDate;

        await _uow.TeacherOccupations.UpdateAsync(occupation, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new TeacherOrganizationRoleUpdatedEvent(occupation, DateTime.UtcNow), ct);

        _logger.LogInformation("Updated teacher occupation {TeacherId} at {OrgId}", command.TeacherId, command.OrganizationId);
    }

    public async Task CloseTeacherOccupationAsync(int teacherId, int organizationId, DateTime closedAtUtc, CancellationToken ct = default)
    {
        var occupation = await _uow.TeacherOccupations.Query()
            .FirstOrDefaultAsync(o => o.TeacherId == teacherId && o.OrganizationId == organizationId, ct);

        if (occupation == null)
            throw new InvalidOperationException($"Teacher occupation not found.");

        occupation.EndDate = closedAtUtc;

        await _uow.TeacherOccupations.UpdateAsync(occupation, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new TeacherRemovedFromOrganizationEvent(occupation, DateTime.UtcNow), ct);

        _logger.LogInformation("Closed teacher occupation {TeacherId} at {OrgId}", teacherId, organizationId);
    }
}

