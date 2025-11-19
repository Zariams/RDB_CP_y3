using ApplicationLayer.DTOs.Admin;

namespace ApplicationLayer.Interfaces.Admin;

public interface IAdminTeacherDisciplineRoleService
{
    Task<int> AssignTeacherToDisciplineAsync(AssignTeacherToDisciplineCommand command, CancellationToken ct = default);
    Task UpdateTeacherDisciplineRoleAsync(UpdateTeacherDisciplineRoleCommand command, CancellationToken ct = default);
    Task RemoveTeacherFromDisciplineAsync(int teacherId, int disciplineId, CancellationToken ct = default);
}

