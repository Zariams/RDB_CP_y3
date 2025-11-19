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

public sealed class AdminTeacherDisciplineRoleService : IAdminTeacherDisciplineRoleService
{
    private readonly IUnitOfWork _uow;
    private readonly IDomainEventDispatcher _eventDispatcher;
    private readonly ILogger<AdminTeacherDisciplineRoleService> _logger;

    public AdminTeacherDisciplineRoleService(
        IUnitOfWork uow,
        IDomainEventDispatcher eventDispatcher,
        ILogger<AdminTeacherDisciplineRoleService> logger)
    {
        _uow = uow;
        _eventDispatcher = eventDispatcher;
        _logger = logger;
    }

    public async Task<int> AssignTeacherToDisciplineAsync(AssignTeacherToDisciplineCommand command, CancellationToken ct = default)
    {
        var teacher = await _uow.Teachers.GetByIdAsync(command.TeacherId, ct);
        if (teacher == null)
            throw new InvalidOperationException($"Teacher with ID {command.TeacherId} not found.");

        var discipline = await _uow.Disciplines.GetByIdAsync(command.DisciplineId, ct);
        if (discipline == null)
            throw new InvalidOperationException($"Discipline with ID {command.DisciplineId} not found.");

        var existing = await _uow.TeacherDisciplineRoles.Query()
            .FirstOrDefaultAsync(r => r.TeacherId == command.TeacherId && r.DisciplineId == command.DisciplineId, ct);

        if (existing != null)
            throw new InvalidOperationException($"Teacher {command.TeacherId} is already assigned to discipline {command.DisciplineId}.");

        var roleType = TeacherDisciplineRoleType.From(command.Role);
        var role = new TeacherDisciplineRole
        {
            TeacherId = command.TeacherId,
            DisciplineId = command.DisciplineId,
            Role = roleType
        };

        await _uow.TeacherDisciplineRoles.AddAsync(role, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new TeacherAssignedToDisciplineEvent(role, DateTime.UtcNow), ct);

        _logger.LogInformation("Assigned teacher {TeacherId} to discipline {DisciplineId} with role {Role}", command.TeacherId, command.DisciplineId, command.Role);
        return command.TeacherId;
    }

    public async Task UpdateTeacherDisciplineRoleAsync(UpdateTeacherDisciplineRoleCommand command, CancellationToken ct = default)
    {
        var role = await _uow.TeacherDisciplineRoles.Query()
            .FirstOrDefaultAsync(r => r.TeacherId == command.TeacherId && r.DisciplineId == command.DisciplineId, ct);

        if (role == null)
            throw new InvalidOperationException($"Teacher discipline role not found.");

        var roleType = TeacherDisciplineRoleType.From(command.Role);
        role.Role = roleType;

        await _uow.TeacherDisciplineRoles.UpdateAsync(role, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new TeacherDisciplineRoleChangedEvent(role, DateTime.UtcNow), ct);

        _logger.LogInformation("Updated teacher {TeacherId} discipline {DisciplineId} role to {Role}", command.TeacherId, command.DisciplineId, command.Role);
    }

    public async Task RemoveTeacherFromDisciplineAsync(int teacherId, int disciplineId, CancellationToken ct = default)
    {
        var role = await _uow.TeacherDisciplineRoles.Query()
            .FirstOrDefaultAsync(r => r.TeacherId == teacherId && r.DisciplineId == disciplineId, ct);

        if (role == null)
            throw new InvalidOperationException($"Teacher discipline role not found.");

        await _uow.TeacherDisciplineRoles.RemoveAsync(role, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new TeacherRemovedFromDisciplineEvent(role, DateTime.UtcNow), ct);

        _logger.LogInformation("Removed teacher {TeacherId} from discipline {DisciplineId}", teacherId, disciplineId);
    }
}

