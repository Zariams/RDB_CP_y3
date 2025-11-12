using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.ValueObjects;

namespace DomainLayer.Interfaces.Services;

public interface ITeacherDisciplineService
{
    Task AssignRoleAsync(TeacherDisciplineAssignRequest request, CancellationToken cancellationToken = default);
    Task UpdateRoleAsync(int teacherId, int disciplineId, TeacherDisciplineUpdateRequest request, CancellationToken cancellationToken = default);
    Task RemoveRoleAsync(int teacherId, int disciplineId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeacherDisciplineSummary>> GetTeacherRolesAsync(int teacherId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeacherDisciplineSummary>> GetTeachersByDisciplineAsync(DisciplineTeacherQuery query, CancellationToken cancellationToken = default);
}

