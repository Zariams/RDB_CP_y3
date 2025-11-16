using ApplicationLayer.DTOs.Public;
using DomainLayer.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using System.Linq;

namespace ApplicationLayer.Services.Public.Impl;

public sealed class OrganizationBrowseAppService : IOrganizationBrowseAppService
{
    private readonly IUnitOfWork _uow;
    private readonly IMemoryCache _cache;

    public OrganizationBrowseAppService(IUnitOfWork uow, IMemoryCache cache)
    {
        _uow = uow;
        _cache = cache;
    }

    public async Task<IReadOnlyList<OrganizationNodeDto>> GetOrganizationTreeAsync(bool includeGroups = false, CancellationToken ct = default)
    {
        var cacheKey = includeGroups ? "public:org:tree:v1:with-groups" : "public:org:tree:v1";
        if (_cache.TryGetValue(cacheKey, out IReadOnlyList<OrganizationNodeDto>? cached) && cached is not null)
        {
            return cached;
        }

        var orgs = await _uow.UniversityOrganizations.ListAsync(ct);

        // Only include allowed types for guests; hide groups unless requested
        var allowed = includeGroups
            ? orgs
            : orgs.Where(o => (string)o.Type != "група").ToList();

        var byParent = allowed.GroupBy(o => o.ParentId)
            .ToDictionary(g => g.Key, g => g.ToList());

        OrganizationNodeDto MapNode(DomainLayer.Entities.UniversityOrganization o)
        {
            var children = byParent.TryGetValue(o.Id, out var list)
                ? list.Select(MapNode).ToList()
                : new List<OrganizationNodeDto>();

            return new OrganizationNodeDto
            {
                Id = (short)o.Id,
                Name = o.Name,
                Type = o.Type.ToString(),
                Children = children
            };
        }

        var roots = byParent.TryGetValue(null, out var rootList)
            ? rootList.Select(MapNode).ToList()
            : new List<OrganizationNodeDto>();

        var result = roots;
        _cache.Set(cacheKey, result, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        });
        return result;
    }

    public async Task<IReadOnlyList<FacultyDto>> GetFacultiesAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue("public:org:faculties:v1", out IReadOnlyList<FacultyDto>? cached) && cached is not null)
        {
            return cached;
        }

        var faculties = await _uow.UniversityOrganizations.ListAsync(x => (string)x.Type == "факультет", ct);
        var dtos = faculties
            .Select(f => new FacultyDto { Id = (short)f.Id, Name = f.Name })
            .ToList();

        _cache.Set("public:org:faculties:v1", dtos, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        });

        return dtos;
    }

    public async Task<IReadOnlyList<DepartmentDto>> GetDepartmentsByFacultyAsync(short facultyId, CancellationToken ct = default)
    {
        var departments = await _uow.UniversityOrganizations.ListAsync(x => x.ParentId == facultyId && (string)x.Type == "кафедра", ct);
        return departments.Select(d => new DepartmentDto
        {
            Id = (short)d.Id,
            Name = d.Name,
            FacultyId = (short)(d.ParentId ?? 0)
        }).ToList();
    }

    public async Task<IReadOnlyList<SpecialityDto>> GetSpecialitiesByDepartmentAsync(short departmentId, CancellationToken ct = default)
    {
        var specialities = await _uow.UniversityOrganizations.ListAsync(x => x.ParentId == departmentId && (string)x.Type == "спеціальність", ct);
        return specialities.Select(s => new SpecialityDto
        {
            Id = (short)s.Id,
            Name = s.Name,
            DepartmentId = (short)(s.ParentId ?? 0)
        }).ToList();
    }
}


