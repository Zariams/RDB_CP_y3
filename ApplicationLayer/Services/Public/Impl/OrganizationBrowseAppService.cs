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

        // Separate root nodes (null ParentId) from child nodes
        var rootNodes = allowed.Where(o => o.ParentId == null).ToList();
        var childNodes = allowed.Where(o => o.ParentId != null).ToList();

        // Group child nodes by ParentId (now guaranteed to be non-null)
        var byParent = childNodes
            .GroupBy(o => o.ParentId!.Value)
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

        var roots = rootNodes.Select(MapNode).ToList();

        var result = roots;
        if (!string.IsNullOrEmpty(cacheKey))
        {
        _cache.Set(cacheKey, result, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        });
        }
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

    public async Task<int> GetFacultiesCountAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue("public:org:faculties:count:v1", out int cached))
        {
            return cached;
        }

        var count = _uow.UniversityOrganizations.Query(x => (string)x.Type == "факультет").Count();
        
        _cache.Set("public:org:faculties:count:v1", count, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        });

        return await Task.FromResult(count);
    }

    public async Task<int> GetDepartmentsCountAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue("public:org:departments:count:v1", out int cached))
        {
            return cached;
        }

        var count = _uow.UniversityOrganizations.Query(x => (string)x.Type == "кафедра").Count();
        
        _cache.Set("public:org:departments:count:v1", count, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        });

        return await Task.FromResult(count);
    }

    public async Task<int> GetSpecialitiesCountAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue("public:org:specialities:count:v1", out int cached))
        {
            return cached;
        }

        var count = _uow.UniversityOrganizations.Query(x => (string)x.Type == "спеціальність").Count();
        
        _cache.Set("public:org:specialities:count:v1", count, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        });

        return await Task.FromResult(count);
    }
}


