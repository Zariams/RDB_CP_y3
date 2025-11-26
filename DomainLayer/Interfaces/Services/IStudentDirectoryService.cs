using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.ValueObjects;

namespace DomainLayer.Interfaces.Services;

public interface IStudentDirectoryService
{
    Task<IReadOnlyList<StudentDirectoryEntry>> ListByOrganizationAsync(
        int organizationId,
        bool includeDescendants,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentDirectoryEntry>> ListBySpecialityAsync(
        int specialityId,
        int enrollYear,
        CancellationToken cancellationToken = default);

    Task<StudentDirectoryProfile?> GetStudentProfileAsync(
        int studentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentDirectoryEntry>> SearchAsync(
        string searchTerm,
        CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<StudentDirectoryEntry>> ListByDisciplineAsync(
        int disciplineId,
        CancellationToken cancellationToken = default);
}


