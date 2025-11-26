using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Entities;
using DomainLayer.Events;
using DomainLayer.Exceptions;
using DomainLayer.Interfaces.Repositories;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;

namespace DomainLayer.Services;

public class StudentAssessmentService : IStudentAssessmentService
{
    private readonly IStudentRepository _studentRepository;
    private readonly IClassSessionRepository _classSessionRepository;
    private readonly IStudentClassMarkRepository _studentClassMarkRepository;
    private readonly IStudentDisciplineMarkRepository _studentDisciplineMarkRepository;
    private readonly ICurriculumPlanRepository _curriculumPlanRepository;
    private readonly IStudentSubmissionRepository _studentSubmissionRepository;
    private readonly IUniversityOrganizationRepository _universityOrganizationRepository;
    private readonly IDomainEventDispatcher _eventDispatcher;

    public StudentAssessmentService(
        IStudentRepository studentRepository,
        IClassSessionRepository classSessionRepository,
        IStudentClassMarkRepository studentClassMarkRepository,
        IStudentDisciplineMarkRepository studentDisciplineMarkRepository,
        ICurriculumPlanRepository curriculumPlanRepository,
        IStudentSubmissionRepository studentSubmissionRepository,
        IUniversityOrganizationRepository universityOrganizationRepository,
        IDomainEventDispatcher eventDispatcher)
    {
        _studentRepository = studentRepository;
        _classSessionRepository = classSessionRepository;
        _studentClassMarkRepository = studentClassMarkRepository;
        _studentDisciplineMarkRepository = studentDisciplineMarkRepository;
        _curriculumPlanRepository = curriculumPlanRepository;
        _studentSubmissionRepository = studentSubmissionRepository;
        _universityOrganizationRepository = universityOrganizationRepository;
        _eventDispatcher = eventDispatcher;
    }

    public Task<IReadOnlyList<StudentClassMark>> GetClassMarksAsync(int studentId, CancellationToken cancellationToken = default) =>
        _studentClassMarkRepository.GetByStudentAsync(studentId, cancellationToken);

    public Task<IReadOnlyList<StudentClassMark>> GetClassMarksByClassAsync(int studentId, int classId, CancellationToken cancellationToken = default) =>
        _studentClassMarkRepository.GetByStudentAndClassAsync(studentId, classId, cancellationToken);

    public Task<IReadOnlyList<StudentDisciplineMark>> GetDisciplineMarksAsync(int studentId, CancellationToken cancellationToken = default) =>
        _studentDisciplineMarkRepository.GetByStudentAsync(studentId, cancellationToken);

    public Task<IReadOnlyList<StudentDisciplineMark>> GetDisciplineMarksByDisciplineAsync(int studentId, int disciplineId, CancellationToken cancellationToken = default) =>
        _studentDisciplineMarkRepository.GetByStudentAndDisciplineAsync(studentId, disciplineId, cancellationToken);

    public async Task<StudentClassMark> RecordClassMarkAsync(StudentClassMarkCreateRequest request, CancellationToken cancellationToken = default)
    {
        ValidateMarkRange(request.MarkHundred);

        var student = await _studentRepository.GetByIdAsync(request.StudentId, cancellationToken)
            ?? throw new NotFoundException($"Student {request.StudentId} was not found.");

        var classSession = await _classSessionRepository.GetByIdAsync(request.ClassId, cancellationToken)
            ?? throw new NotFoundException($"Class {request.ClassId} was not found.");

        EnsureMarkDoesNotExceedMaximum(request.MarkHundred, classSession);
        await EnsureStudentBelongsToDiscipline(student, classSession, cancellationToken);

        if (request.SubmissionId.HasValue)
        {
            await EnsureSubmissionMatchesAsync(request.SubmissionId.Value, request.StudentId, request.ClassId, cancellationToken);
        }

        var tryNumber = await ResolveTryNumberAsync(request, cancellationToken);

        var existingMark = await _studentClassMarkRepository.GetAsync(request.StudentId, request.ClassId, tryNumber, cancellationToken);
        if (existingMark is not null)
        {
            throw new DomainException($"Mark already exists for student {request.StudentId}, class {request.ClassId}, try {tryNumber}.");
        }

        var mark = new StudentClassMark
        {
            StudentId = request.StudentId,
            ClassId = request.ClassId,
            TryNumber = tryNumber,
            MarkHundred = request.MarkHundred,
            EvaluationDate = request.EvaluationDate.Date,
            TeacherId = request.TeacherId,
            SubmissionId = request.SubmissionId
        };

        await _studentClassMarkRepository.AddAsync(mark, cancellationToken);

        await _eventDispatcher.DispatchAsync(new StudentClassMarkRecordedEvent(mark, DateTime.UtcNow), cancellationToken);

        return mark;
    }

    public async Task<IReadOnlyList<StudentRatingEntry>> BuildOrganizationRatingAsync(
        int organizationId,
        bool includeDescendants,
        CancellationToken cancellationToken = default)
    {
        var organizationIds = await ResolveOrganizationIdsAsync(organizationId, includeDescendants, cancellationToken);
        var organizationIdList = organizationIds.ToList();

        // Load all students using ListAsync (which uses raw SQL with AES_DECRYPT)
        var allStudents = await _studentRepository.ListAsync(cancellationToken);
        
        // Filter and project in memory
        var studentMetrics = allStudents
            .Where(student => organizationIdList.Contains(student.GroupId))
            .Select(student => new
            {
                student.Id,
                student.LastName,
                student.FirstName,
                student.MiddleName,
                student.AverageScore,
                GroupName = student.Group != null ? student.Group.Name : string.Empty
            })
            .ToList();

        var ratingEntries = BuildRatingEntries(
            studentMetrics
                .Select(metric => new RatingSource(
                    metric.Id,
                    ComposeFullName(metric.LastName, metric.FirstName, metric.MiddleName),
                    metric.GroupName,
                    metric.AverageScore))
                .ToList());

        await _eventDispatcher.DispatchAsync(
            new StudentRatingGeneratedEvent("Organization", organizationId, DateTime.UtcNow),
            cancellationToken);

        return ratingEntries;
    }

    public async Task<IReadOnlyList<StudentRatingEntry>> BuildDisciplineRatingAsync(
        int disciplineId,
        CancellationToken cancellationToken = default)
    {
        var markSnapshots = _studentDisciplineMarkRepository.Query()
            .Where(mark => mark.DisciplineId == disciplineId && mark.IsBestTry == true)
            .Select(mark => new
            {
                mark.StudentId,
                mark.MarkHundred,
                mark.Student,
                DisciplineName = mark.Discipline != null ? mark.Discipline.Name : string.Empty
            })
            .ToList();

        var disciplineName = markSnapshots.FirstOrDefault()?.DisciplineName ?? string.Empty;

        var ratingEntries = BuildRatingEntries(
            markSnapshots
                .Select(snapshot =>
                {
                    var fullName = snapshot.Student?.GetFullName() ?? string.Empty;
                    return new RatingSource(snapshot.StudentId, fullName, disciplineName, snapshot.MarkHundred);
                })
                .ToList());

        await _eventDispatcher.DispatchAsync(
            new StudentRatingGeneratedEvent("Discipline", disciplineId, DateTime.UtcNow),
            cancellationToken);

        return ratingEntries;
    }

    public async Task<StudentClassMark> UpdateClassMarkAsync(StudentClassMarkUpdateRequest request, CancellationToken cancellationToken = default)
    {
        ValidateMarkRange(request.MarkHundred);

        var mark = await _studentClassMarkRepository.GetAsync(request.StudentId, request.ClassId, request.TryNumber, cancellationToken)
            ?? throw new NotFoundException($"Mark not found for student {request.StudentId}, class {request.ClassId}, try {request.TryNumber}.");

        var classSession = await _classSessionRepository.GetByIdAsync(request.ClassId, cancellationToken)
            ?? throw new NotFoundException($"Class {request.ClassId} was not found.");

        EnsureMarkDoesNotExceedMaximum(request.MarkHundred, classSession);

        if (request.SubmissionId.HasValue)
        {
            await EnsureSubmissionMatchesAsync(request.SubmissionId.Value, request.StudentId, request.ClassId, cancellationToken);
        }

        mark.MarkHundred = request.MarkHundred;
        mark.EvaluationDate = request.EvaluationDate.Date;
        mark.TeacherId = request.TeacherId;
        mark.SubmissionId = request.SubmissionId;

        await _studentClassMarkRepository.UpdateAsync(mark, cancellationToken);

        await _eventDispatcher.DispatchAsync(new StudentClassMarkUpdatedEvent(mark, DateTime.UtcNow), cancellationToken);

        return mark;
    }

    public async Task RemoveClassMarkAsync(StudentClassMarkKey key, CancellationToken cancellationToken = default)
    {
        var mark = await _studentClassMarkRepository.GetAsync(key.StudentId, key.ClassId, key.TryNumber, cancellationToken)
            ?? throw new NotFoundException($"Mark not found for student {key.StudentId}, class {key.ClassId}, try {key.TryNumber}.");

        await _studentClassMarkRepository.RemoveAsync(mark, cancellationToken);

        await _eventDispatcher.DispatchAsync(new StudentClassMarkRemovedEvent(key.StudentId, key.ClassId, key.TryNumber, DateTime.UtcNow), cancellationToken);
    }

    public async Task<StudentDisciplineMark> RecordDisciplineMarkAsync(StudentDisciplineMarkCreateRequest request, CancellationToken cancellationToken = default)
    {
        ValidateMarkRange(request.MarkHundred);

        var student = await _studentRepository.GetByIdAsync(request.StudentId, cancellationToken)
            ?? throw new NotFoundException($"Student {request.StudentId} was not found.");

        await EnsureStudentEnrolledInDiscipline(student, request.DisciplineId, cancellationToken);

        var tryNumber = await ResolveDisciplineTryNumberAsync(request, cancellationToken);

        var existingMark = await _studentDisciplineMarkRepository.GetAsync(request.StudentId, request.DisciplineId, tryNumber, cancellationToken);
        if (existingMark is not null)
        {
            throw new DomainException($"Discipline mark already exists for student {request.StudentId}, discipline {request.DisciplineId}, try {tryNumber}.");
        }

        var mark = new StudentDisciplineMark
        {
            StudentId = request.StudentId,
            DisciplineId = request.DisciplineId,
            TryNumber = tryNumber,
            MarkHundred = request.MarkHundred,
            MarkNational = request.MarkNational,
            EvaluationDate = request.EvaluationDate.Date,
            TeacherId = request.TeacherId
        };

        await _studentDisciplineMarkRepository.AddAsync(mark, cancellationToken);

        await _eventDispatcher.DispatchAsync(new StudentDisciplineMarkRecordedEvent(mark, DateTime.UtcNow), cancellationToken);

        return mark;
    }

    public async Task<StudentDisciplineMark> UpdateDisciplineMarkAsync(StudentDisciplineMarkUpdateRequest request, CancellationToken cancellationToken = default)
    {
        ValidateMarkRange(request.MarkHundred);

        var mark = await _studentDisciplineMarkRepository.GetAsync(request.StudentId, request.DisciplineId, request.TryNumber, cancellationToken)
            ?? throw new NotFoundException($"Discipline mark not found for student {request.StudentId}, discipline {request.DisciplineId}, try {request.TryNumber}.");

        var student = await _studentRepository.GetByIdAsync(request.StudentId, cancellationToken)
            ?? throw new NotFoundException($"Student {request.StudentId} was not found.");

        await EnsureStudentEnrolledInDiscipline(student, request.DisciplineId, cancellationToken);

        mark.MarkHundred = request.MarkHundred;
        mark.MarkNational = request.MarkNational;
        mark.EvaluationDate = request.EvaluationDate.Date;
        mark.TeacherId = request.TeacherId;

        await _studentDisciplineMarkRepository.UpdateAsync(mark, cancellationToken);

        await _eventDispatcher.DispatchAsync(new StudentDisciplineMarkUpdatedEvent(mark, DateTime.UtcNow), cancellationToken);

        return mark;
    }

    public async Task RemoveDisciplineMarkAsync(StudentDisciplineMarkKey key, CancellationToken cancellationToken = default)
    {
        var mark = await _studentDisciplineMarkRepository.GetAsync(key.StudentId, key.DisciplineId, key.TryNumber, cancellationToken)
            ?? throw new NotFoundException($"Discipline mark not found for student {key.StudentId}, discipline {key.DisciplineId}, try {key.TryNumber}.");

        await _studentDisciplineMarkRepository.RemoveAsync(mark, cancellationToken);

        await _eventDispatcher.DispatchAsync(new StudentDisciplineMarkRemovedEvent(key.StudentId, key.DisciplineId, key.TryNumber, DateTime.UtcNow), cancellationToken);
    }

    private static void ValidateMarkRange(byte markHundred)
    {
        if (markHundred > 100)
        {
            throw new DomainException("Mark must be between 0 and 100.");
        }
    }

    private static void EnsureMarkDoesNotExceedMaximum(byte markHundred, ClassSession classSession)
    {
        if (markHundred > classSession.MaxMark)
        {
            throw new DomainException($"Mark ({markHundred}) exceeds the maximum allowed value ({classSession.MaxMark}) for class {classSession.Id}.");
        }
    }

    private async Task EnsureStudentBelongsToDiscipline(Student student, ClassSession classSession, CancellationToken cancellationToken)
    {
        if (!student.SpecialityId.HasValue)
        {
            throw new DomainException($"Student {student.Id} is not assigned to a speciality.");
        }

        var disciplineId = classSession.DisciplineId ?? throw new DomainException($"Class {classSession.Id} is not associated with a discipline.");

        var plans = await _curriculumPlanRepository.ListAsync(
            cp => cp.DisciplineId == disciplineId
                  && cp.SpecialityId == student.SpecialityId
                  && cp.EnrollYear == student.EnrollYear
                  && cp.Type == CurriculumPlanType.Discipline,
            cancellationToken);

        if (!plans.Any())
        {
            throw new DomainException($"Student {student.Id} is not enrolled in discipline {disciplineId} for class {classSession.Id}.");
        }
    }

    private async Task EnsureSubmissionMatchesAsync(int submissionId, int studentId, int classId, CancellationToken cancellationToken)
    {
        var submission = await _studentSubmissionRepository.GetByIdAsync(submissionId, cancellationToken)
            ?? throw new NotFoundException($"Submission {submissionId} was not found.");

        if (submission.StudentId != studentId || submission.ClassId != classId)
        {
            throw new DomainException("Submission does not belong to the specified student and class.");
        }
    }

    private async Task<byte> ResolveTryNumberAsync(StudentClassMarkCreateRequest request, CancellationToken cancellationToken)
    {
        if (request.TryNumber.HasValue)
        {
            if (request.TryNumber.Value == 0)
            {
                throw new DomainException("Try number must be greater than zero.");
            }

            return request.TryNumber.Value;
        }

        var next = await _studentClassMarkRepository.GetNextTryNumberAsync(request.StudentId, request.ClassId, cancellationToken);
        if (next == byte.MaxValue)
        {
            throw new DomainException("Maximum number of tries reached for this student and class.");
        }

        return next;
    }

    private async Task EnsureStudentEnrolledInDiscipline(Student student, int disciplineId, CancellationToken cancellationToken)
    {
        if (!student.SpecialityId.HasValue)
        {
            throw new DomainException($"Student {student.Id} is not assigned to a speciality.");
        }

        var plans = await _curriculumPlanRepository.ListAsync(
            cp => cp.DisciplineId == disciplineId
                  && cp.SpecialityId == student.SpecialityId
                  && cp.EnrollYear == student.EnrollYear
                  && cp.Type == CurriculumPlanType.Discipline,
            cancellationToken);

        if (!plans.Any())
        {
            throw new DomainException($"Student {student.Id} is not enrolled in discipline {disciplineId}.");
        }
    }

    private async Task<byte> ResolveDisciplineTryNumberAsync(StudentDisciplineMarkCreateRequest request, CancellationToken cancellationToken)
    {
        if (request.TryNumber.HasValue)
        {
            if (request.TryNumber.Value == 0)
            {
                throw new DomainException("Try number must be greater than zero.");
            }

            return request.TryNumber.Value;
        }

        var next = await _studentDisciplineMarkRepository.GetNextTryNumberAsync(request.StudentId, request.DisciplineId, cancellationToken);
        if (next == byte.MaxValue)
        {
            throw new DomainException("Maximum number of tries reached for this student and discipline.");
        }

        return next;
    }

    private async Task<HashSet<int>> ResolveOrganizationIdsAsync(int organizationId, bool includeDescendants, CancellationToken cancellationToken)
    {
        if (!includeDescendants)
        {
            return new HashSet<int> { organizationId };
        }

        var allOrganizations = await _universityOrganizationRepository.ListAsync(cancellationToken);
        var lookup = allOrganizations
            .GroupBy(org => org.ParentId)
            .ToDictionary(group => group.Key, group => group.Select(o => o.Id).ToList());

        var result = new HashSet<int> { organizationId };
        var stack = new Stack<int>(new[] { organizationId });

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (lookup.TryGetValue(current, out var children))
            {
                foreach (var child in children)
                {
                    if (result.Add(child))
                    {
                        stack.Push(child);
                    }
                }
            }
        }

        return result;
    }

    private static IReadOnlyList<StudentRatingEntry> BuildRatingEntries(IReadOnlyList<RatingSource> sources)
    {
        var ordered = sources
            .OrderByDescending(source => source.AverageMarkHundred ?? 0d)
            .ThenBy(source => source.FullName)
            .ToList();

        var results = new List<StudentRatingEntry>(ordered.Count);
        double? previousScore = null;
        var position = 0;
        var densePosition = 0;

        foreach (var source in ordered)
        {
            position++;

            if (previousScore == null || !previousScore.Value.Equals(source.AverageMarkHundred ?? 0d))
            {
                densePosition = position;
                previousScore = source.AverageMarkHundred ?? 0d;
            }

            var score = source.AverageMarkHundred ?? 0d;
            var national = ToNationalMark(score);

            results.Add(new StudentRatingEntry(
                source.StudentId,
                source.FullName,
                source.ContextName,
                score,
                national,
                densePosition));
        }

        return results;
    }

    private static string ComposeFullName(string lastName, string firstName, string? middleName)
    {
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(lastName))
        {
            parts.Add(lastName);
        }

        if (!string.IsNullOrWhiteSpace(firstName))
        {
            parts.Add(firstName);
        }

        if (!string.IsNullOrWhiteSpace(middleName))
        {
            parts.Add(middleName);
        }

        return string.Join(" ", parts);
    }

    private static string ToNationalMark(double score)
    {
        if (score >= 90)
        {
            return NationalMark.Excellent.Value;
        }

        if (score >= 75)
        {
            return NationalMark.Good.Value;
        }

        if (score >= 60)
        {
            return NationalMark.Satisfactory.Value;
        }

        return NationalMark.Unsatisfactory.Value;
    }

    private sealed record RatingSource(int StudentId, string FullName, string ContextName, double? AverageMarkHundred);
}

