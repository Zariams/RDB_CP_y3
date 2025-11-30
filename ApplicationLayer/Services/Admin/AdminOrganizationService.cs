using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using Microsoft.Extensions.Logging;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminOrganizationService : IAdminOrganizationService
{
    private readonly IUnitOfWork _uow;
    private readonly IUniversityOrganizationService _universityOrganizationService;
    private readonly ITeacherOrganizationService _teacherOrganizationService;
    private readonly ILogger<AdminOrganizationService> _logger;

    public AdminOrganizationService(
        IUnitOfWork uow,
        IUniversityOrganizationService universityOrganizationService,
        ITeacherOrganizationService teacherOrganizationService,
        ILogger<AdminOrganizationService> logger)
    {
        _uow = uow;
        _universityOrganizationService = universityOrganizationService;
        _teacherOrganizationService = teacherOrganizationService;
        _logger = logger;
    }

    public async Task<int> CreateOrganizationUnitAsync(CreateOrganizationUnitCommand command, CancellationToken ct = default)
    {
        var request = new UniversityOrganizationCreateRequest(
            command.Name,
            UniversityOrganizationType.From(command.Type),
            command.ParentId);

        var org = await _universityOrganizationService.CreateAsync(request, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Created organization unit {OrgId} ({Name})", org.Id, command.Name);
        return org.Id;
    }

    public async Task UpdateOrganizationUnitAsync(UpdateOrganizationUnitCommand command, CancellationToken ct = default)
    {
        var request = new UniversityOrganizationUpdateRequest(
            command.Name,
            null, // Type not in UpdateOrganizationUnitCommand
            command.ParentId);

        await _universityOrganizationService.UpdateAsync(command.Id, request, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Updated organization unit {OrgId}", command.Id);
    }

    public async Task DeleteOrganizationUnitAsync(int organizationUnitId, CancellationToken ct = default)
    {
        await _universityOrganizationService.RemoveAsync(organizationUnitId, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Deleted organization unit {OrgId}", organizationUnitId);
    }

    public async Task<int> AssignTeacherOccupationAsync(AssignTeacherOccupationCommand command, CancellationToken ct = default)
    {
        var request = new TeacherOccupationAssignRequest(
            command.TeacherId,
            command.OrganizationId,
            TeacherOccupationType.From(command.OccupationType),
            command.StartDate ?? DateTime.UtcNow,
            command.EndDate);

        await _teacherOrganizationService.AssignOccupationAsync(request, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Assigned teacher {TeacherId} to organization {OrgId}", command.TeacherId, command.OrganizationId);
        return command.TeacherId;
    }

    public async Task UpdateTeacherOccupationAsync(UpdateTeacherOccupationCommand command, CancellationToken ct = default)
    {
        // Get the occupation to determine the occupation type
        var occupations = await _uow.TeacherOccupations.ListAsync(
            o => o.TeacherId == command.TeacherId && o.OrganizationId == command.OrganizationId,
            ct);

        var occupation = occupations.FirstOrDefault();
        if (occupation == null)
            throw new InvalidOperationException($"Teacher occupation not found.");

        var request = new TeacherOccupationUpdateRequest(
            TeacherOccupationType.From(command.OccupationType),
            command.StartDate ?? DateTime.UtcNow,
            command.EndDate);

        await _teacherOrganizationService.UpdateOccupationAsync(
            command.TeacherId,
            command.OrganizationId,
            occupation.OccupationType,
            request,
            ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Updated teacher occupation {TeacherId} at {OrgId}", command.TeacherId, command.OrganizationId);
    }

    public async Task CloseTeacherOccupationAsync(int teacherId, int organizationId, DateTime closedAtUtc, CancellationToken ct = default)
    {
        // Get the occupation to determine the occupation type
        var occupations = await _uow.TeacherOccupations.ListAsync(
            o => o.TeacherId == teacherId && o.OrganizationId == organizationId,
            ct);

        var occupation = occupations.FirstOrDefault();
        if (occupation == null)
            throw new InvalidOperationException($"Teacher occupation not found.");

        await _teacherOrganizationService.CloseOccupationAsync(
            teacherId,
            organizationId,
            occupation.OccupationType,
            ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Closed teacher occupation {TeacherId} at {OrgId}", teacherId, organizationId);
    }
}
