using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Entities;
using DomainLayer.ValueObjects;

namespace DomainLayer.Interfaces.Services;

public interface IUniversityOrganizationService
{
    Task<IReadOnlyList<UniversityOrganizationNode>> GetHierarchyAsync(
        int? rootOrganizationId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UniversityOrganization>> ListByTypeAsync(
        UniversityOrganizationType type,
        int? parentId,
        CancellationToken cancellationToken = default);

    Task<UniversityOrganization> CreateAsync(
        UniversityOrganizationCreateRequest request,
        CancellationToken cancellationToken = default);

    Task<UniversityOrganization> UpdateAsync(
        int organizationId,
        UniversityOrganizationUpdateRequest request,
        CancellationToken cancellationToken = default);

    Task RemoveAsync(
        int organizationId,
        CancellationToken cancellationToken = default);
}



