using ApplicationLayer.DTOs.Admin;

namespace ApplicationLayer.Interfaces.Admin;

public interface IAdminOrganizationService
{
    Task<int> CreateOrganizationUnitAsync(CreateOrganizationUnitCommand command, CancellationToken ct = default);
    Task UpdateOrganizationUnitAsync(UpdateOrganizationUnitCommand command, CancellationToken ct = default);
    Task DeleteOrganizationUnitAsync(int organizationUnitId, CancellationToken ct = default);
    Task<int> AssignTeacherOccupationAsync(AssignTeacherOccupationCommand command, CancellationToken ct = default);
    Task UpdateTeacherOccupationAsync(UpdateTeacherOccupationCommand command, CancellationToken ct = default);
    Task CloseTeacherOccupationAsync(int teacherId, int organizationId, DateTime closedAtUtc, CancellationToken ct = default);
}

