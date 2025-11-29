using System.Linq;
using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;

namespace DomainLayer.Services;

public class AdminSubmissionService : IAdminSubmissionService
{
    private readonly IStudentSubmissionRepository _submissionRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly IStudentClassMarkRepository _markRepository;
    private readonly IClassSessionRepository _classRepository;
    private readonly ITopicRepository _topicRepository;
    private readonly IDisciplineRepository _disciplineRepository;
    private readonly IStudentSubmissionAttachmentRepository _attachmentRepository;

    public AdminSubmissionService(
        IStudentSubmissionRepository submissionRepository,
        IStudentRepository studentRepository,
        IStudentClassMarkRepository markRepository,
        IClassSessionRepository classRepository,
        ITopicRepository topicRepository,
        IDisciplineRepository disciplineRepository,
        IStudentSubmissionAttachmentRepository attachmentRepository)
    {
        _submissionRepository = submissionRepository;
        _studentRepository = studentRepository;
        _markRepository = markRepository;
        _classRepository = classRepository;
        _topicRepository = topicRepository;
        _disciplineRepository = disciplineRepository;
        _attachmentRepository = attachmentRepository;
    }

    public async Task<IReadOnlyList<AdminSubmissionEntry>> SearchSubmissionsAsync(
        int? studentId,
        int? classId,
        int? disciplineId,
        string? submissionType,
        bool? isGraded,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        // Load all submissions using ListAsync
        var allSubmissions = await _submissionRepository.ListAsync(cancellationToken);
        
        // Load related entities separately
        var allStudents = await _studentRepository.ListAsync(cancellationToken);
        var allClasses = await _classRepository.ListAsync(cancellationToken);
        var allTopics = await _topicRepository.ListAsync(cancellationToken);
        var allDisciplines = await _disciplineRepository.ListAsync(cancellationToken);
        var allMarks = await _markRepository.ListAsync(cancellationToken);

        // Build lookup dictionaries
        var studentDict = allStudents.ToDictionary(s => s.Id);
        var classDict = allClasses.ToDictionary(c => c.Id);
        var topicDict = allTopics.ToDictionary(t => t.Id);
        var disciplineDict = allDisciplines.ToDictionary(d => d.Id);
        
        // Get graded submission IDs if needed
        var gradedSubmissionIds = new HashSet<int>();
        if (isGraded.HasValue)
        {
            gradedSubmissionIds = allMarks
                .Where(m => m.SubmissionId.HasValue)
                .Select(m => m.SubmissionId!.Value)
                .Distinct()
                .ToHashSet();
        }

        // Build marks by submission dictionary
        var marksBySubmission = allMarks
            .Where(m => m.SubmissionId.HasValue)
            .GroupBy(m => m.SubmissionId!.Value)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(m => m.MarkHundred).FirstOrDefault());

        // Apply filters in memory
        var filteredSubmissions = allSubmissions.AsEnumerable();

        if (studentId.HasValue)
        {
            filteredSubmissions = filteredSubmissions.Where(s => s.StudentId == studentId.Value);
        }

        if (classId.HasValue)
        {
            filteredSubmissions = filteredSubmissions.Where(s => s.ClassId == classId.Value);
        }

        if (disciplineId.HasValue)
        {
            filteredSubmissions = filteredSubmissions.Where(s =>
            {
                if (!classDict.ContainsKey(s.ClassId))
                    return false;
                var classSession = classDict[s.ClassId];
                if (classSession.TopicId == 0 || !topicDict.ContainsKey(classSession.TopicId))
                    return false;
                var topic = topicDict[classSession.TopicId];
                return topic.DisciplineId == disciplineId.Value;
            });
        }

        if (!string.IsNullOrWhiteSpace(submissionType))
        {
            filteredSubmissions = filteredSubmissions.Where(s => s.SubmissionType.ToString() == submissionType);
        }

        if (fromDate.HasValue)
        {
            filteredSubmissions = filteredSubmissions.Where(s => s.SubmittedAt >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            filteredSubmissions = filteredSubmissions.Where(s => s.SubmittedAt <= toDate.Value);
        }

        if (isGraded.HasValue)
        {
            if (isGraded.Value)
            {
                filteredSubmissions = filteredSubmissions.Where(s => gradedSubmissionIds.Contains(s.Id));
            }
            else
            {
                filteredSubmissions = filteredSubmissions.Where(s => !gradedSubmissionIds.Contains(s.Id));
            }
        }

        // Map to DTOs
        return filteredSubmissions
            .OrderByDescending(s => s.SubmittedAt)
            .Select(s =>
            {
                var student = studentDict.ContainsKey(s.StudentId) ? studentDict[s.StudentId] : null;
                var classSession = classDict.ContainsKey(s.ClassId) ? classDict[s.ClassId] : null;
                var topic = classSession != null && classSession.TopicId != 0 && topicDict.ContainsKey(classSession.TopicId)
                    ? topicDict[classSession.TopicId]
                    : null;
                var discipline = topic != null && disciplineDict.ContainsKey(topic.DisciplineId)
                    ? disciplineDict[topic.DisciplineId]
                    : null;

                var bestMark = marksBySubmission.GetValueOrDefault(s.Id);

                return new AdminSubmissionEntry(
                    s.Id,
                    s.StudentId,
                    student?.GetFullName() ?? "Unknown",
                    s.ClassId,
                    classSession?.Name ?? "Unknown",
                    discipline?.Name ?? string.Empty,
                    s.SubmissionType.ToString(),
                    s.SubmittedAt,
                    bestMark != null,
                    bestMark?.MarkHundred,
                    bestMark != null ? GetNationalMark(bestMark.MarkHundred) : null
                );
            })
            .ToList();
    }

    public async Task<AdminSubmissionDetail?> GetSubmissionDetailAsync(
        int submissionId,
        CancellationToken cancellationToken = default)
    {
        // Use GetByIdAsync
        var submission = await _submissionRepository.GetByIdAsync(submissionId, cancellationToken);
        if (submission == null)
            return null;

        // Load related entities separately
        var student = await _studentRepository.GetByIdAsync(submission.StudentId, cancellationToken);
        var classSession = await _classRepository.GetByIdAsync(submission.ClassId, cancellationToken);
        
        Topic? topic = null;
        Discipline? discipline = null;
        if (classSession != null && classSession.TopicId != 0)
        {
            topic = await _topicRepository.GetByIdAsync(classSession.TopicId, cancellationToken);
            if (topic != null)
            {
                discipline = await _disciplineRepository.GetByIdAsync(topic.DisciplineId, cancellationToken);
            }
        }

        // Load attachments separately using ListAsync with predicate
        var allAttachments = await _attachmentRepository.ListAsync(
            a => a.SubmissionId == submissionId,
            cancellationToken);

        // Load marks
        var allMarks = await _markRepository.ListAsync(cancellationToken);
        var bestMark = allMarks
            .Where(m => m.SubmissionId == submissionId)
            .OrderByDescending(m => m.MarkHundred)
            .FirstOrDefault();

        return new AdminSubmissionDetail(
            submission.Id,
            submission.StudentId,
            student?.GetFullName() ?? "Unknown",
            submission.ClassId,
            classSession?.Name ?? "Unknown",
            discipline?.Name ?? string.Empty,
            submission.SubmissionType.ToString(),
            submission.TextAnswer,
            allAttachments.Select(a => new AdminSubmissionAttachment(
                a.Id,
                a.FileName,
                a.FilePath,
                a.ContentType,
                a.FileSize,
                a.UploadedAt
            )).ToList(),
            submission.SubmittedAt,
            bestMark != null,
            bestMark?.MarkHundred,
            bestMark != null ? GetNationalMark(bestMark.MarkHundred) : null
        );
    }

    private static string GetNationalMark(byte markHundred)
    {
        return markHundred >= 90 ? "Відмінно" :
               markHundred >= 75 ? "Добре" :
               markHundred >= 60 ? "Задовільно" :
               markHundred >= 50 ? "Незадовільно" : "Незараховано";
    }
}

