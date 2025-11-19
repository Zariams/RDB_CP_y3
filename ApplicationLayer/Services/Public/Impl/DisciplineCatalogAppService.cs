using ApplicationLayer.DTOs.Public;
using DomainLayer.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using System.Linq;

namespace ApplicationLayer.Services.Public.Impl;

public sealed class DisciplineCatalogAppService : IDisciplineCatalogAppService
{
    private readonly IUnitOfWork _uow;
    private readonly IMemoryCache _cache;

    public DisciplineCatalogAppService(IUnitOfWork uow, IMemoryCache cache)
    {
        _uow = uow;
        _cache = cache;
    }

    public async Task<PagedResultDto<DisciplineListItemDto>> SearchDisciplinesAsync(string? term, int page, int pageSize, CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;
        if (pageSize > 100) pageSize = 100;
        term = term?.Trim();

        var cacheKey = $"public:disciplines:q={term}:p={page}:s={pageSize}:v1";
        if (_cache.TryGetValue(cacheKey, out PagedResultDto<DisciplineListItemDto>? cached) && cached is not null)
        {
            return cached;
        }

        var query = _uow.Disciplines.Query();
        if (!string.IsNullOrEmpty(term))
        {
            query = query.Where(d => d.Name.Contains(term));
        }

        var total = query.Count();
        var items = query
            .OrderBy(d => d.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new DisciplineListItemDto
            {
                Id = (short)d.Id,
                Name = d.Name,
                ControlType = d.ControlTypeId
            })
            .ToList();

        var result = new PagedResultDto<DisciplineListItemDto>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };

        _cache.Set(cacheKey, result, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        });

        return result;
    }

    public async Task<DisciplineDetailDto?> GetDisciplineByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await _uow.Disciplines.GetByIdAsync(id, ct);
        if (entity is null) return null;

        return new DisciplineDetailDto
        {
            Id = (short)entity.Id,
            Name = entity.Name,
            ControlType = entity.ControlTypeId,
            Topics = null // optional for guest; can be added later
        };
    }

    public async Task<int> GetDisciplinesCountAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue("public:disciplines:count:v1", out int cached))
        {
            return cached;
        }

        var count = _uow.Disciplines.Query().Count();
        
        _cache.Set("public:disciplines:count:v1", count, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        });

        return await Task.FromResult(count);
    }
}


