using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.ValueObjects;

namespace DomainLayer.Interfaces.Services;

public interface ITeacherOrganizationService
{
    Task AssignOccupationAsync(TeacherOccupationAssignRequest request, CancellationToken cancellationToken = default);
    Task UpdateOccupationAsync(int teacherId, int organizationId, TeacherOccupationType occupationType, TeacherOccupationUpdateRequest request, CancellationToken cancellationToken = default);
    Task CloseOccupationAsync(int teacherId, int organizationId, TeacherOccupationType occupationType, CancellationToken cancellationToken = default);
    Task RemoveOccupationAsync(int teacherId, int organizationId, TeacherOccupationType occupationType, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeacherOccupationSummary>> GetTeacherOccupationsAsync(int teacherId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeacherOccupationSummary>> GetTeachersByOrganizationAsync(OrganizationTeacherQuery query, CancellationToken cancellationToken = default);
}

