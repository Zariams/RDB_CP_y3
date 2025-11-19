using ApplicationLayer.DTOs.Public;

namespace ApplicationLayer.Services.Public;

public interface IOrganizationBrowseAppService
{
    Task<IReadOnlyList<OrganizationNodeDto>> GetOrganizationTreeAsync(bool includeGroups = false, CancellationToken ct = default);
    Task<IReadOnlyList<FacultyDto>> GetFacultiesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<DepartmentDto>> GetDepartmentsByFacultyAsync(short facultyId, CancellationToken ct = default);
    Task<IReadOnlyList<SpecialityDto>> GetSpecialitiesByDepartmentAsync(short departmentId, CancellationToken ct = default);
    Task<int> GetFacultiesCountAsync(CancellationToken ct = default);
    Task<int> GetDepartmentsCountAsync(CancellationToken ct = default);
    Task<int> GetSpecialitiesCountAsync(CancellationToken ct = default);
}


