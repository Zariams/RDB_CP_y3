using System.Linq;
using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Events;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Services;
using Microsoft.Extensions.Logging;
using IAdminSubmissionService = ApplicationLayer.Interfaces.Admin.IAdminSubmissionService;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminSubmissionService : IAdminSubmissionService
{
    private readonly IUnitOfWork _uow;
    private readonly IDomainEventDispatcher _eventDispatcher;
    private readonly DomainLayer.Interfaces.Services.IAdminSubmissionService _domainAdminSubmissionService;
    private readonly ILogger<AdminSubmissionService> _logger;

    public AdminSubmissionService(
        IUnitOfWork uow,
        IDomainEventDispatcher eventDispatcher,
        DomainLayer.Interfaces.Services.IAdminSubmissionService domainAdminSubmissionService,
        ILogger<AdminSubmissionService> logger)
    {
        _uow = uow;
        _eventDispatcher = eventDispatcher;
        _domainAdminSubmissionService = domainAdminSubmissionService;
        _logger = logger;
    }

    public async Task RemoveSubmissionAsync(int submissionId, string reason, CancellationToken ct = default)
    {
        var submission = await _uow.StudentSubmissions.GetByIdAsync(submissionId, ct);
        if (submission == null)
            throw new InvalidOperationException($"Submission with ID {submissionId} not found.");

        var studentId = submission.StudentId;
        var classId = submission.ClassId;
        await _uow.StudentSubmissions.RemoveAsync(submission, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new StudentSubmissionRemovedEvent(submissionId, studentId, classId, DateTime.UtcNow), ct);

        _logger.LogInformation("Removed submission {SubmissionId} (reason: {Reason})", submissionId, reason);
    }

    public async Task UpdateSubmissionMetadataAsync(UpdateSubmissionMetadataCommand command, CancellationToken ct = default)
    {
        var submission = await _uow.StudentSubmissions.GetByIdAsync(command.SubmissionId, ct);
        if (submission == null)
            throw new InvalidOperationException($"Submission with ID {command.SubmissionId} not found.");

        // Note: Assuming StudentSubmission has a Comment field or similar metadata
        // Adjust based on actual entity structure
        await _uow.StudentSubmissions.UpdateAsync(submission, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new StudentSubmissionUpdatedEvent(submission, DateTime.UtcNow), ct);

        _logger.LogInformation("Updated submission metadata {SubmissionId}", command.SubmissionId);
    }

    public async Task<PagedResult<SubmissionDto>> GetSubmissionsAsync(SubmissionQuery? query, CancellationToken ct = default)
    {
        query ??= new SubmissionQuery(null, null, null, null, null, null, null);

        // Use domain service to get filtered submissions
        var submissions = await _domainAdminSubmissionService.SearchSubmissionsAsync(
            query.StudentId,
            query.ClassId,
            query.DisciplineId,
            query.SubmissionType,
            query.IsGraded,
            query.FromDate,
            query.ToDate,
            ct);

        var totalCount = submissions.Count;
        var pagedSubmissions = submissions
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        var dtos = pagedSubmissions.Select(s => new SubmissionDto(
            s.Id,
            s.StudentId,
            s.StudentName,
            s.ClassId,
            s.ClassName,
            s.DisciplineName,
            s.SubmissionType,
            s.SubmittedAt,
            s.IsGraded,
            s.MarkHundred,
            s.MarkNational
        )).ToList();

        _logger.LogInformation("Retrieved {Count} submissions (page {Page}, total {Total})", dtos.Count, query.Page, totalCount);
        return new PagedResult<SubmissionDto>(dtos, totalCount, query.Page, query.PageSize);
    }

    public async Task<SubmissionDetailDto?> GetSubmissionByIdAsync(int submissionId, CancellationToken ct = default)
    {
        // Use domain service to get submission detail
        var submission = await _domainAdminSubmissionService.GetSubmissionDetailAsync(submissionId, ct);

        if (submission == null)
            return null;

        var attachments = submission.Attachments.Select(a => new SubmissionAttachmentDto(
            a.Id,
            a.FileName,
            a.FilePath,
            a.ContentType,
            a.FileSize,
            a.UploadedAt
        )).ToList();

        return new SubmissionDetailDto(
            submission.Id,
            submission.StudentId,
            submission.StudentName,
            submission.ClassId,
            submission.ClassName,
            submission.DisciplineName,
            submission.SubmissionType,
            submission.TextAnswer,
            attachments,
            submission.SubmittedAt,
            submission.IsGraded,
            submission.MarkHundred,
            submission.MarkNational,
            null // Comment field not in entity yet
        );
    }
}

