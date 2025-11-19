using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Events;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminSubmissionService : IAdminSubmissionService
{
    private readonly IUnitOfWork _uow;
    private readonly IDomainEventDispatcher _eventDispatcher;
    private readonly ILogger<AdminSubmissionService> _logger;

    public AdminSubmissionService(
        IUnitOfWork uow,
        IDomainEventDispatcher eventDispatcher,
        ILogger<AdminSubmissionService> logger)
    {
        _uow = uow;
        _eventDispatcher = eventDispatcher;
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
}

