using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using Microsoft.Extensions.Logging;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminTeacherDisciplineRoleService : IAdminTeacherDisciplineRoleService
{
    private readonly IUnitOfWork _uow;
    private readonly ITeacherDisciplineService _teacherDisciplineService;
    private readonly ILogger<AdminTeacherDisciplineRoleService> _logger;

    public AdminTeacherDisciplineRoleService(
        IUnitOfWork uow,
        ITeacherDisciplineService teacherDisciplineService,
        ILogger<AdminTeacherDisciplineRoleService> logger)
    {
        _uow = uow;
        _teacherDisciplineService = teacherDisciplineService;
        _logger = logger;
    }

    public async Task<int> AssignTeacherToDisciplineAsync(AssignTeacherToDisciplineCommand command, CancellationToken ct = default)
    {
        var request = new TeacherDisciplineAssignRequest(
            command.TeacherId,
            command.DisciplineId,
            TeacherDisciplineRoleType.From(command.Role));

        await _teacherDisciplineService.AssignRoleAsync(request, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Assigned teacher {TeacherId} to discipline {DisciplineId} with role {Role}", command.TeacherId, command.DisciplineId, command.Role);
        return command.TeacherId;
    }

    public async Task UpdateTeacherDisciplineRoleAsync(UpdateTeacherDisciplineRoleCommand command, CancellationToken ct = default)
    {
        var request = new TeacherDisciplineUpdateRequest(
            TeacherDisciplineRoleType.From(command.Role));

        await _teacherDisciplineService.UpdateRoleAsync(
            command.TeacherId,
            command.DisciplineId,
            request,
            ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Updated teacher {TeacherId} discipline {DisciplineId} role to {Role}", command.TeacherId, command.DisciplineId, command.Role);
    }

    public async Task RemoveTeacherFromDisciplineAsync(int teacherId, int disciplineId, CancellationToken ct = default)
    {
        await _teacherDisciplineService.RemoveRoleAsync(teacherId, disciplineId, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Removed teacher {TeacherId} from discipline {DisciplineId}", teacherId, disciplineId);
    }
}
