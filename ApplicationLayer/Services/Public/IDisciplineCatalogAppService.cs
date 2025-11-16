using ApplicationLayer.DTOs.Public;

namespace ApplicationLayer.Services.Public;

public interface IDisciplineCatalogAppService
{
    Task<PagedResultDto<DisciplineListItemDto>> SearchDisciplinesAsync(string? term, int page, int pageSize, CancellationToken ct = default);
    Task<DisciplineDetailDto?> GetDisciplineByIdAsync(short id, CancellationToken ct = default);
}


