using ApplicationLayer.DTOs.Public;
using DomainLayer.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using System.Linq;

namespace ApplicationLayer.Services.Public.Impl;

public sealed class CurriculumBrowseAppService : ICurriculumBrowseAppService
{
    private readonly IUnitOfWork _uow;
    private readonly IMemoryCache _cache;

    public CurriculumBrowseAppService(IUnitOfWork uow, IMemoryCache cache)
    {
        _uow = uow;
        _cache = cache;
    }

    public async Task<IReadOnlyList<CurriculumNodeDto>> GetCurriculumBySpecialityAsync(short specialityId, CancellationToken ct = default)
    {
        var cacheKey = $"public:curriculum:speciality:{specialityId}:v1";
        if (_cache.TryGetValue(cacheKey, out IReadOnlyList<CurriculumNodeDto>? cached) && cached is not null)
        {
            return cached;
        }

        var items = await _uow.CurriculumPlans.ListAsync(x => x.SpecialityId == specialityId, ct);
        var dtos = items.Select(Map).ToList();

        _cache.Set(cacheKey, dtos, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        });
        return dtos;
    }

    public async Task<IReadOnlyList<short>> GetEnrollYearsAsync(short specialityId, CancellationToken ct = default)
    {
        var items = await _uow.CurriculumPlans.ListAsync(x => x.SpecialityId == specialityId && x.EnrollYear != null, ct);
        return items.Select(x => (short)(x.EnrollYear ?? 0)).Distinct().OrderBy(x => x).ToList();
    }

    public async Task<IReadOnlyList<SemesterDto>> GetSemestersAsync(short specialityId, short enrollYear, CancellationToken ct = default)
    {
        var semesters = await _uow.CurriculumPlans.ListAsync(x => x.SpecialityId == specialityId && x.EnrollYear == enrollYear && (string)x.Type == "семестр", ct);
        return semesters.Select(s => new SemesterDto { Id = s.Id, Name = s.Name }).ToList();
    }

    public async Task<IReadOnlyList<CurriculumNodeDto>> GetDisciplinesAsync(short specialityId, short enrollYear, int semesterPlanId, CancellationToken ct = default)
    {
        var disciplines = await _uow.CurriculumPlans.ListAsync(x => x.SpecialityId == specialityId && x.EnrollYear == enrollYear && x.ParentId == semesterPlanId && (string)x.Type == "дисципліна", ct);
        return disciplines.Select(Map).ToList();
    }

    private static CurriculumNodeDto Map(DomainLayer.Entities.CurriculumPlan cp) => new()
    {
        Id = cp.Id,
        Name = cp.Name,
        Type = cp.Type.ToString(),
        ParentId = cp.ParentId,
        DisciplineId = cp.DisciplineId,
        SpecialityId = cp.SpecialityId,
        EnrollYear = cp.EnrollYear,
        PlannedHours = cp.PlannedHours
    };
}


