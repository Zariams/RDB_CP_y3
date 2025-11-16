using ApplicationLayer.DTOs.Public;

namespace ApplicationLayer.Services.Public;

public interface ICurriculumBrowseAppService
{
    Task<IReadOnlyList<CurriculumNodeDto>> GetCurriculumBySpecialityAsync(short specialityId, CancellationToken ct = default);
    Task<IReadOnlyList<short>> GetEnrollYearsAsync(short specialityId, CancellationToken ct = default);
    Task<IReadOnlyList<SemesterDto>> GetSemestersAsync(short specialityId, short enrollYear, CancellationToken ct = default);
    Task<IReadOnlyList<CurriculumNodeDto>> GetDisciplinesAsync(short specialityId, short enrollYear, int semesterPlanId, CancellationToken ct = default);
}


