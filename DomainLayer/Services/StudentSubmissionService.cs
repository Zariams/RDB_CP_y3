using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Entities;
using DomainLayer.Events;
using DomainLayer.Exceptions;
using DomainLayer.Interfaces.Repositories;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;

namespace DomainLayer.Services;

public class StudentSubmissionService : IStudentSubmissionService
{
    private readonly IStudentRepository _studentRepository;
    private readonly IClassSessionRepository _classSessionRepository;
    private readonly IStudentSubmissionRepository _submissionRepository;
    private readonly IStudentSubmissionAttachmentRepository _attachmentRepository;
    private readonly ICurriculumPlanRepository _curriculumPlanRepository;
    private readonly IDomainEventDispatcher _eventDispatcher;

    public StudentSubmissionService(
        IStudentRepository studentRepository,
        IClassSessionRepository classSessionRepository,
        IStudentSubmissionRepository submissionRepository,
        IStudentSubmissionAttachmentRepository attachmentRepository,
        ICurriculumPlanRepository curriculumPlanRepository,
        IDomainEventDispatcher eventDispatcher)
    {
        _studentRepository = studentRepository;
        _classSessionRepository = classSessionRepository;
        _submissionRepository = submissionRepository;
        _attachmentRepository = attachmentRepository;
        _curriculumPlanRepository = curriculumPlanRepository;
        _eventDispatcher = eventDispatcher;
    }

    public async Task<StudentSubmission> CreateSubmissionAsync(
        StudentSubmissionCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var student = await _studentRepository.GetByIdAsync(request.StudentId, cancellationToken)
                      ?? throw new NotFoundException($"Student {request.StudentId} was not found.");

        if (!student.SpecialityId.HasValue)
        {
            throw new DomainException("Student is not assigned to a speciality.");
        }

        var classSession = await EnsureClassExistsAsync(request.ClassId, cancellationToken);
        await EnsureStudentEnrolledInDisciplineAsync(student, classSession, cancellationToken);
        await EnsureSubmissionNotExistsAsync(request.StudentId, request.ClassId);

        var submission = new StudentSubmission
        {
            StudentId = request.StudentId,
            ClassId = request.ClassId,
            SubmittedAt = DateTime.UtcNow,
            SubmissionType = DetermineSubmissionType(request),
            TextAnswer = NormalizeOptional(request.TextAnswer)
        };

        if (request.Attachments?.Count > 0)
        {
            foreach (var attachmentRequest in request.Attachments)
            {
                submission.Attachments.Add(CreateAttachment(attachmentRequest));
            }
        }

        await _submissionRepository.AddAsync(submission, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new StudentSubmissionUploadedEvent(submission, DateTime.UtcNow),
            cancellationToken);

        return submission;
    }

    public async Task<StudentSubmission> UpdateSubmissionAsync(
        int submissionId,
        StudentSubmissionUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var submission = await _submissionRepository.GetByIdAsync(submissionId, cancellationToken)
                         ?? throw new NotFoundException($"Submission {submissionId} was not found.");

        await EnsureSubmissionNotGradedAsync(submission.Id, cancellationToken);

        submission.TextAnswer = NormalizeOptional(request.TextAnswer);
        submission.SubmittedAt = DateTime.UtcNow;
        submission.SubmissionType = DetermineSubmissionType(submission, request);

        var existingAttachments = await _attachmentRepository.ListAsync(
            attachment => attachment.SubmissionId == submission.Id,
            cancellationToken);

        foreach (var attachment in existingAttachments)
        {
            await _attachmentRepository.RemoveAsync(attachment, cancellationToken);
        }

        submission.Attachments.Clear();

        if (request.Attachments?.Count > 0)
        {
            foreach (var attachmentRequest in request.Attachments)
            {
                submission.Attachments.Add(CreateAttachment(attachmentRequest));
            }
        }

        await _submissionRepository.UpdateAsync(submission, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new StudentSubmissionUpdatedEvent(submission, DateTime.UtcNow),
            cancellationToken);

        return submission;
    }

    public async Task RemoveSubmissionAsync(int submissionId, CancellationToken cancellationToken = default)
    {
        var submission = await _submissionRepository.GetByIdAsync(submissionId, cancellationToken)
                         ?? throw new NotFoundException($"Submission {submissionId} was not found.");

        await EnsureSubmissionNotGradedAsync(submission.Id, cancellationToken);

        var attachments = await _attachmentRepository.ListAsync(
            attachment => attachment.SubmissionId == submission.Id,
            cancellationToken);

        foreach (var attachment in attachments)
        {
            await _attachmentRepository.RemoveAsync(attachment, cancellationToken);
        }

        await _submissionRepository.RemoveAsync(submission, cancellationToken);

        await _eventDispatcher.DispatchAsync(
            new StudentSubmissionRemovedEvent(submission.Id, submission.StudentId, submission.ClassId, DateTime.UtcNow),
            cancellationToken);
    }

    public Task<IReadOnlyList<StudentSubmissionSummary>> GetSubmissionsByClassAsync(
        int classId,
        CancellationToken cancellationToken = default) =>
        QuerySummaries(
            submission => submission.ClassId == classId,
            cancellationToken);

    public Task<IReadOnlyList<StudentSubmissionSummary>> GetSubmissionsByClassForStudentAsync(
        int classId,
        int studentId,
        CancellationToken cancellationToken = default) =>
        QuerySummaries(
            submission => submission.ClassId == classId && submission.StudentId == studentId,
            cancellationToken);

    public Task<IReadOnlyList<StudentSubmissionSummary>> GetSubmissionsByStudentAsync(
        int studentId,
        CancellationToken cancellationToken = default) =>
        QuerySummaries(
            submission => submission.StudentId == studentId,
            cancellationToken);

    public Task<IReadOnlyList<StudentSubmissionSummary>> GetSubmissionsByDisciplineAsync(
        int disciplineId,
        CancellationToken cancellationToken = default) =>
        QuerySummaries(
            submission => submission.Class != null
                          && submission.Class.DisciplineId == disciplineId
                          || (submission.Class != null
                              && submission.Class.Topic != null
                              && submission.Class.Topic.DisciplineId == disciplineId),
            cancellationToken);

    public Task<IReadOnlyList<StudentSubmissionSummary>> GetSubmissionsByDisciplineForStudentAsync(
        int disciplineId,
        int studentId,
        CancellationToken cancellationToken = default) =>
        QuerySummaries(
            submission => submission.StudentId == studentId
                          && (submission.Class != null
                              && submission.Class.DisciplineId == disciplineId
                              || submission.Class != null
                              && submission.Class.Topic != null
                              && submission.Class.Topic.DisciplineId == disciplineId),
            cancellationToken);

    public Task<IReadOnlyList<StudentSubmissionSummary>> GetGradePendingSubmissionsAsync(
        CancellationToken cancellationToken = default) =>
        QuerySummaries(
            submission => !submission.ClassMarks.Any(),
            cancellationToken);

    public Task<IReadOnlyList<StudentSubmissionSummary>> GetGradePendingSubmissionsByClassAsync(
        int classId,
        CancellationToken cancellationToken = default) =>
        QuerySummaries(
            submission => submission.ClassId == classId && !submission.ClassMarks.Any(),
            cancellationToken);

    public Task<IReadOnlyList<StudentSubmissionSummary>> GetGradePendingSubmissionsByDisciplineAsync(
        int disciplineId,
        CancellationToken cancellationToken = default) =>
        QuerySummaries(
            submission =>
                !submission.ClassMarks.Any()
                && submission.Class != null
                && (
                    (submission.Class.DisciplineId.HasValue && submission.Class.DisciplineId == disciplineId)
                    || (submission.Class.Topic != null && submission.Class.Topic.DisciplineId == disciplineId)),
            cancellationToken);

    public Task<IReadOnlyList<StudentSubmissionSummary>> GetGradePendingSubmissionsByStudentAsync(
        int studentId,
        CancellationToken cancellationToken = default) =>
        QuerySummaries(
            submission => submission.StudentId == studentId && !submission.ClassMarks.Any(),
            cancellationToken);

    public async Task<IReadOnlyList<ClassAssignmentSummary>> GetPendingClassesForStudentAsync(
        int studentId,
        CancellationToken cancellationToken = default)
    {
        var student = await _studentRepository.GetByIdAsync(studentId, cancellationToken)
                      ?? throw new NotFoundException($"Student {studentId} was not found.");

        if (!student.SpecialityId.HasValue)
        {
            throw new DomainException("Student is not assigned to a speciality.");
        }

        var disciplineIds = await GetStudentDisciplineIdsAsync(student, cancellationToken);

        if (disciplineIds.Count == 0)
        {
            return Array.Empty<ClassAssignmentSummary>();
        }

        return GetPendingClassesCommon(
            studentId,
            disciplineIds,
            _classSessionRepository.Query(),
            _submissionRepository.Query());
    }

    public async Task<IReadOnlyList<ClassAssignmentSummary>> GetPendingClassesForStudentByDisciplineAsync(
        int studentId,
        int disciplineId,
        CancellationToken cancellationToken = default)
    {
        var student = await _studentRepository.GetByIdAsync(studentId, cancellationToken)
                      ?? throw new NotFoundException($"Student {studentId} was not found.");

        if (!student.SpecialityId.HasValue)
        {
            throw new DomainException("Student is not assigned to a speciality.");
        }

        var disciplineIds = await GetStudentDisciplineIdsAsync(student, cancellationToken);
        if (!disciplineIds.Contains(disciplineId))
        {
            return Array.Empty<ClassAssignmentSummary>();
        }

        return GetPendingClassesCommon(
            studentId,
            new HashSet<int> { disciplineId },
            _classSessionRepository.Query(),
            _submissionRepository.Query());
    }

    private async Task<IReadOnlyList<StudentSubmissionSummary>> QuerySummaries(
        Expression<Func<StudentSubmission, bool>> predicate,
        CancellationToken cancellationToken)
    {
        // Use Query() to get IQueryable, then materialize with includes before complex projection
        var submissionsQuery = _submissionRepository.Query()
            .Where(predicate);

        // Materialize the query first to load all navigation properties
        // Note: Navigation properties will be loaded if lazy loading is enabled,
        // otherwise we may need explicit Includes (but that would require EF Core reference in Domain layer)
        var submissions = submissionsQuery
            .ToList();

        // Now do the projection in memory
        var summaries = submissions
            .Select(submission => new StudentSubmissionSummary(
                submission.Id,
                submission.StudentId,
                submission.ClassId,
                submission.Class != null
                    ? submission.Class.DisciplineId ?? (submission.Class.Topic != null ? submission.Class.Topic.DisciplineId : 0)
                    : 0,
                submission.Class != null && submission.Class.Discipline != null
                    ? submission.Class.Discipline.Name
                    : submission.Class != null && submission.Class.Topic != null && submission.Class.Topic.Discipline != null
                        ? submission.Class.Topic.Discipline.Name
                        : string.Empty,
                submission.Class != null ? submission.Class.Name : string.Empty,
                submission.Student != null ? submission.Student.GetFullName() : string.Empty,
                submission.ClassMarks.Any(),
                submission.ClassMarks
                    .OrderByDescending(mark => mark.EvaluationDate)
                    .Select(mark => (byte?)mark.MarkHundred)
                    .FirstOrDefault(),
                null,
                submission.ClassMarks
                    .OrderByDescending(mark => mark.EvaluationDate)
                    .Select(mark => mark.Teacher != null
                        ? $"{mark.Teacher.LastName} {mark.Teacher.FirstName}"
                        : null)
                    .FirstOrDefault(),
                submission.TextAnswer,
                submission.Attachments
                    .OrderBy(attachment => attachment.FileName)
                    .Select(attachment => new StudentSubmissionAttachmentInfo(
                        attachment.Id,
                        attachment.FileName,
                        attachment.FilePath,
                        attachment.ContentType,
                        attachment.FileSize))
                    .ToList(),
                submission.SubmittedAt))
            .OrderByDescending(summary => summary.SubmittedAtUtc)
            .ToList();

        return summaries;
    }

    private async Task<ClassSession> EnsureClassExistsAsync(int classId, CancellationToken cancellationToken)
    {
        var classSession = await _classSessionRepository.GetByIdAsync(classId, cancellationToken)
                           ?? throw new NotFoundException($"Class {classId} was not found.");

        return classSession;
    }

    private async Task EnsureStudentEnrolledInDisciplineAsync(
        Student student,
        ClassSession classSession,
        CancellationToken cancellationToken)
    {
        var disciplineId = ResolveDisciplineId(classSession);

        var exists = await _curriculumPlanRepository.ListAsync(
            plan => plan.Type == CurriculumPlanType.Discipline
                    && plan.DisciplineId == disciplineId
                    && plan.SpecialityId == student.SpecialityId
                    && plan.EnrollYear == student.EnrollYear,
            cancellationToken);

        if (exists.Count == 0)
        {
            throw new DomainException("Student is not enrolled in the discipline for this class.");
        }
    }

    private Task EnsureSubmissionNotExistsAsync(
        int studentId,
        int classId)
    {
        var exists = _submissionRepository.Query()
            .Any(submission => submission.StudentId == studentId && submission.ClassId == classId);

        if (exists)
        {
            throw new DomainException("Submission already exists for this class.");
        }

        return Task.CompletedTask;
    }

    private Task EnsureSubmissionNotGradedAsync(int submissionId, CancellationToken cancellationToken)
    {
        var graded = _submissionRepository.Query()
            .Any(submission => submission.Id == submissionId && submission.ClassMarks.Any());

        if (graded)
        {
            throw new DomainException("Submission is already graded and cannot be modified.");
        }

        return Task.CompletedTask;
    }

    private static SubmissionType DetermineSubmissionType(StudentSubmissionCreateRequest request) =>
        request.Attachments != null && request.Attachments.Count > 0
            ? SubmissionType.File
            : SubmissionType.Text;

    private static SubmissionType DetermineSubmissionType(StudentSubmission submission, StudentSubmissionUpdateRequest request) =>
        request.Attachments != null && request.Attachments.Count > 0
            ? SubmissionType.File
            : submission.SubmissionType;

    private static StudentSubmissionAttachment CreateAttachment(StudentSubmissionAttachmentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FilePath))
        {
            throw new DomainException("Attachment file path must be provided.");
        }

        return new StudentSubmissionAttachment
        {
            FileName = request.FileName,
            FilePath = request.FilePath,
            ContentType = request.ContentType,
            FileSize = request.FileSize,
            UploadedAt = DateTime.UtcNow
        };
    }

    private static int ResolveDisciplineId(ClassSession classSession)
    {
        if (classSession.DisciplineId.HasValue)
        {
            return classSession.DisciplineId.Value;
        }

        if (classSession.Topic?.DisciplineId != null)
        {
            return classSession.Topic.DisciplineId;
        }

        throw new DomainException("Class is not associated with a discipline.");
    }

    private async Task<HashSet<int>> GetStudentsForDisciplineAsync(int disciplineId, CancellationToken cancellationToken)
    {
        var plans = await _curriculumPlanRepository.ListAsync(
            plan => plan.Type == CurriculumPlanType.Discipline
                    && plan.DisciplineId == disciplineId
                    && plan.SpecialityId.HasValue
                    && plan.EnrollYear.HasValue,
            cancellationToken);

        var studentIds = new HashSet<int>();

        foreach (var plan in plans)
        {
            var students = await _studentRepository.ListAsync(
                student => student.SpecialityId == plan.SpecialityId && student.EnrollYear == plan.EnrollYear,
                cancellationToken);

            foreach (var student in students)
            {
                studentIds.Add(student.Id);
            }
        }

        return studentIds;
    }

    private async Task<HashSet<int>> GetStudentDisciplineIdsAsync(Student student, CancellationToken cancellationToken)
    {
        var plans = await _curriculumPlanRepository.ListAsync(
            plan => plan.Type == CurriculumPlanType.Discipline
                    && plan.SpecialityId == student.SpecialityId
                    && plan.EnrollYear == student.EnrollYear
                    && plan.DisciplineId.HasValue,
            cancellationToken);

        return plans
            .Select(plan => plan.DisciplineId!.Value)
            .Distinct()
            .ToHashSet();
    }

    private static IReadOnlyList<ClassAssignmentSummary> GetPendingClassesCommon(
        int studentId,
        HashSet<int> disciplineIds,
        IQueryable<ClassSession> classQuery,
        IQueryable<StudentSubmission> submissionQuery)
    {
        var submittedClassIds = submissionQuery
            .Where(submission => submission.StudentId == studentId)
            .Select(submission => submission.ClassId)
            .ToList()
            .ToHashSet();

        var outstanding = classQuery
            .Where(classSession =>
                (classSession.DisciplineId.HasValue && disciplineIds.Contains(classSession.DisciplineId.Value))
                || (!classSession.DisciplineId.HasValue
                    && classSession.Topic != null
                    && disciplineIds.Contains(classSession.Topic.DisciplineId)))
            .Where(classSession => !submittedClassIds.Contains(classSession.Id))
            .Select(classSession => new ClassAssignmentSummary(
                classSession.Id,
                classSession.Name,
                classSession.DisciplineId ?? classSession.Topic!.DisciplineId,
                classSession.Discipline != null
                    ? classSession.Discipline.Name
                    : classSession.Topic != null && classSession.Topic.Discipline != null
                        ? classSession.Topic.Discipline.Name
                        : string.Empty,
                null))
            .OrderBy(summary => summary.DisciplineName)
            .ThenBy(summary => summary.ClassName)
            .ToList();

        return outstanding;
    }

    public async Task<SubmissionProgressSummary> GetSubmissionProgressForClassAsync(
        int classId,
        CancellationToken cancellationToken = default)
    {
        var classSession = await EnsureClassExistsAsync(classId, cancellationToken);
        var disciplineId = ResolveDisciplineId(classSession);
        var expectedStudentIds = await GetStudentsForDisciplineAsync(disciplineId, cancellationToken);

        var submissions = _submissionRepository.Query()
            .Where(submission => submission.ClassId == classId)
            .Select(submission => new
            {
                submission.StudentId,
                HasGrade = submission.ClassMarks.Any()
            })
            .ToList();

        var submittedStudents = submissions.Select(s => s.StudentId).Distinct().ToList();
        var gradedStudents = submissions.Where(s => s.HasGrade).Select(s => s.StudentId).Distinct().ToList();

        var classProgress = new ClassSubmissionProgress(
            classSession.Id,
            classSession.Name,
            expectedStudentIds.Count,
            submittedStudents.Count,
            gradedStudents.Count);

        return new SubmissionProgressSummary(
            "Class",
            classSession.Id,
            expectedStudentIds.Count,
            submittedStudents.Count,
            gradedStudents.Count,
            new[] { classProgress });
    }

    public async Task<SubmissionProgressSummary> GetSubmissionProgressForDisciplineAsync(
        int disciplineId,
        CancellationToken cancellationToken = default)
    {
        var expectedStudentIds = await GetStudentsForDisciplineAsync(disciplineId, cancellationToken);

        var classes = _classSessionRepository.Query()
            .Where(classSession =>
                (classSession.DisciplineId.HasValue && classSession.DisciplineId == disciplineId)
                || (!classSession.DisciplineId.HasValue
                    && classSession.Topic != null
                    && classSession.Topic.DisciplineId == disciplineId))
            .Select(classSession => new
            {
                classSession.Id,
                classSession.Name,
                DisciplineName = classSession.Discipline != null
                    ? classSession.Discipline.Name
                    : classSession.Topic != null && classSession.Topic.Discipline != null
                        ? classSession.Topic.Discipline.Name
                        : string.Empty
            })
            .ToList();

        var submissions = _submissionRepository.Query()
            .Where(submission =>
                submission.Class != null
                && (
                    (submission.Class.DisciplineId.HasValue && submission.Class.DisciplineId == disciplineId)
                    || (submission.Class.Topic != null && submission.Class.Topic.DisciplineId == disciplineId)))
            .Select(submission => new
            {
                submission.ClassId,
                submission.StudentId,
                HasGrade = submission.ClassMarks.Any()
            })
            .ToList();

        var submittedStudentIds = new HashSet<int>();
        var gradedStudentIds = new HashSet<int>();

        var classProgress = classes
            .Select(cls =>
            {
                var classSubmissions = submissions.Where(s => s.ClassId == cls.Id).ToList();
                var submitted = classSubmissions.Select(s => s.StudentId).Distinct().ToList();
                var graded = classSubmissions.Where(s => s.HasGrade).Select(s => s.StudentId).Distinct().ToList();

                foreach (var id in submitted)
                {
                    submittedStudentIds.Add(id);
                }

                foreach (var id in graded)
                {
                    gradedStudentIds.Add(id);
                }

                return new ClassSubmissionProgress(
                    cls.Id,
                    cls.Name,
                    expectedStudentIds.Count,
                    submitted.Count,
                    graded.Count);
            })
            .OrderBy(progress => progress.ClassName)
            .ToList();

        return new SubmissionProgressSummary(
            "Discipline",
            disciplineId,
            expectedStudentIds.Count,
            submittedStudentIds.Count,
            gradedStudentIds.Count,
            classProgress);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}


