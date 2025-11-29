using ApplicationLayer.DTOs.Admin;
using InfrastructureLayer.Services.Interfaces;

namespace ApplicationLayer.Interfaces.Admin;

public interface IAdminRatingsService
{
    Task<IReadOnlyList<StudentRatingDto>> GetRatingsAsync(RatingQuery query, CancellationToken ct = default);
    Task<ExportResult> ExportRatingsCsvAsync(RatingQuery query, CancellationToken ct = default);
    Task<ExportResult> ExportRatingsExcelAsync(RatingQuery query, CancellationToken ct = default);
}

