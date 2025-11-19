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
        // First try to find enroll years for the speciality
        var items = await _uow.CurriculumPlans.ListAsync(x => x.SpecialityId == specialityId && x.EnrollYear != null, ct);
        var enrollYears = items.Select(x => (short)(x.EnrollYear ?? 0)).Distinct().OrderBy(x => x).ToList();
        
        // If no enroll years found, try the parent department (cathedra)
        if (!enrollYears.Any())
        {
            var speciality = await _uow.UniversityOrganizations.GetByIdAsync((int)specialityId, ct);
            if (speciality != null && speciality.ParentId.HasValue)
            {
                // Check if parent is a department (кафедра)
                var parent = await _uow.UniversityOrganizations.GetByIdAsync(speciality.ParentId.Value, ct);
                if (parent != null && (string)parent.Type == "кафедра")
                {
                    // Try to find enroll years for the department
                    var departmentItems = await _uow.CurriculumPlans.ListAsync(
                        x => x.SpecialityId == parent.Id && x.EnrollYear != null, ct);
                    enrollYears = departmentItems.Select(x => (short)(x.EnrollYear ?? 0)).Distinct().OrderBy(x => x).ToList();
                }
            }
        }
        
        return enrollYears;
    }

    public async Task<IReadOnlyList<SemesterDto>> GetSemestersAsync(short enrollYear, CancellationToken ct = default)
    {
        // Find the enroll year node (parent of semesters) for this speciality and year
        var enrollYearNodes = await _uow.CurriculumPlans.ListAsync(
            x => x.Name == enrollYear.ToString()
                && (string)x.Type == "рік набору", 
            ct);
        
        if (!enrollYearNodes.Any())
        {
            return new List<SemesterDto>();
        }

        // Get all enroll year node IDs
        var enrollYearNodeIds = enrollYearNodes.Select(n => n.Id).ToList();

        // Find semesters that are children of these enroll year nodes
        var semesters = await _uow.CurriculumPlans.ListAsync(
            x => x.ParentId.HasValue 
                && enrollYearNodeIds.Contains(x.ParentId.Value) 
                && (string)x.Type == "семестр", 
            ct);
        
        return semesters.Select(s => new SemesterDto { Id = s.Id, Name = s.Name }).DistinctBy(s => s.Id).ToList();
    }

    public async Task<IReadOnlyList<CurriculumNodeDto>> GetDisciplinesAsync(short specialityId, short enrollYear, int semesterPlanId, CancellationToken ct = default)
    {
        // Disciplines are children of the semester node (ParentId = semesterPlanId)
        // First try to find disciplines for the speciality
        var disciplines = await _uow.CurriculumPlans.ListAsync(
            x => x.ParentId == semesterPlanId 
                && (string)x.Type == "дисципліна" 
                && x.SpecialityId == specialityId 
                && x.EnrollYear == enrollYear, 
            ct);
        
        // If no disciplines found, try the parent cathedra (cathedra)
        if (!disciplines.Any())
        {
            var speciality = await _uow.UniversityOrganizations.GetByIdAsync((int)specialityId, ct);
            if (speciality != null && speciality.ParentId.HasValue)
            {
                // Check if parent is a cathedra (кафедра)
                var parent = await _uow.UniversityOrganizations.GetByIdAsync(speciality.ParentId.Value, ct);
                if (parent != null && (string)parent.Type == "кафедра")
                {
                    // Try to find disciplines for the cathedra
                    disciplines = await _uow.CurriculumPlans.ListAsync(
                        x => x.ParentId == semesterPlanId 
                            && (string)x.Type == "дисципліна" 
                            && x.SpecialityId == parent.Id 
                            && x.EnrollYear == enrollYear, 
                        ct);
                }
            }
        }
        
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


