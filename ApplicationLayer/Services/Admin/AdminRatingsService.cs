using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Interfaces;
using InfrastructureLayer.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminRatingsService : IAdminRatingsService
{
    private readonly IUnitOfWork _uow;
    private readonly ICsvExportService _csvExportService;
    private readonly ILogger<AdminRatingsService> _logger;

    public AdminRatingsService(
        IUnitOfWork uow,
        ICsvExportService csvExportService,
        ILogger<AdminRatingsService> logger)
    {
        _uow = uow;
        _csvExportService = csvExportService;
        _logger = logger;
    }

    public async Task<IReadOnlyList<StudentRatingDto>> GetRatingsAsync(RatingQuery query, CancellationToken ct = default)
    {
        var ratingsQuery = _uow.Students.Query()
            .Include(s => s.Group)
            .Include(s => s.Speciality)
            .Include(s => s.DisciplineMarks)
            .AsQueryable();

        if (query.GroupId.HasValue)
        {
            ratingsQuery = ratingsQuery.Where(s => s.GroupId == query.GroupId.Value);
        }

        if (query.SpecialityId.HasValue)
        {
            ratingsQuery = ratingsQuery.Where(s => s.SpecialityId == query.SpecialityId.Value);
        }

        if (query.FacultyId.HasValue)
        {
            // Assuming faculty is a parent of speciality/group
            ratingsQuery = ratingsQuery.Where(s => s.Speciality != null && s.Speciality.ParentId == query.FacultyId.Value);
        }

        var students = await ratingsQuery.ToListAsync(ct);

        var ratings = students.Select(s =>
        {
            var bestDisciplineMark = s.DisciplineMarks
                .Where(m => m.IsBestTry == true)
                .OrderByDescending(m => m.MarkHundred)
                .FirstOrDefault();

            return new StudentRatingDto(
                s.Id,
                s.GetFullName(),
                s.GroupId,
                s.Group?.Name,
                s.SpecialityId,
                s.Speciality?.Name,
                s.Group?.Parent?.Parent?.Id,
                s.Group?.Parent?.Parent?.Name,
                bestDisciplineMark?.MarkHundred ?? 0,
                bestDisciplineMark?.MarkNational.ToString() ?? string.Empty,
                s.AverageScore
            );
        })
        .OrderByDescending(r => r.MarkHundred)
        .ThenByDescending(r => r.AverageScore)
        .ToList();

        _logger.LogInformation("Retrieved {Count} ratings", ratings.Count);
        return ratings;
    }

    public async Task<ExportResult> ExportRatingsCsvAsync(RatingQuery query, CancellationToken ct = default)
    {
        var ratings = await GetRatingsAsync(query, ct);
        var fileNameBase = $"ratings_{DateTime.UtcNow:yyyyMMdd_HHmmss}";
        return await _csvExportService.ExportAsync(ratings, fileNameBase, ct);
    }
}

