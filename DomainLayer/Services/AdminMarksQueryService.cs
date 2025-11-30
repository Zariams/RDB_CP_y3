using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Interfaces.Repositories;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;

namespace DomainLayer.Services;

public class AdminMarksQueryService : IAdminMarksQueryService
{
    private readonly IStudentClassMarkRepository _classMarkRepository;
    private readonly IStudentDisciplineMarkRepository _disciplineMarkRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly IClassSessionRepository _classSessionRepository;
    private readonly IDisciplineRepository _disciplineRepository;
    private readonly ITeacherRepository _teacherRepository;
    private readonly ITopicRepository _topicRepository;

    public AdminMarksQueryService(
        IStudentClassMarkRepository classMarkRepository,
        IStudentDisciplineMarkRepository disciplineMarkRepository,
        IStudentRepository studentRepository,
        IClassSessionRepository classSessionRepository,
        IDisciplineRepository disciplineRepository,
        ITeacherRepository teacherRepository,
        ITopicRepository topicRepository)
    {
        _classMarkRepository = classMarkRepository;
        _disciplineMarkRepository = disciplineMarkRepository;
        _studentRepository = studentRepository;
        _classSessionRepository = classSessionRepository;
        _disciplineRepository = disciplineRepository;
        _teacherRepository = teacherRepository;
        _topicRepository = topicRepository;
    }

    public async Task<IReadOnlyList<AdminClassMarkEntry>> GetClassMarksAsync(
        int? studentId,
        int? classId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        // Load all marks using ListAsync
        var allMarks = await _classMarkRepository.ListAsync(cancellationToken);

        // Apply filters in memory
        var filteredMarks = allMarks.AsEnumerable();

        if (studentId.HasValue)
        {
            filteredMarks = filteredMarks.Where(m => m.StudentId == studentId.Value);
        }

        if (classId.HasValue)
        {
            filteredMarks = filteredMarks.Where(m => m.ClassId == classId.Value);
        }

        if (fromDate.HasValue)
        {
            filteredMarks = filteredMarks.Where(m => m.EvaluationDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            filteredMarks = filteredMarks.Where(m => m.EvaluationDate <= toDate.Value);
        }

        var marks = filteredMarks.OrderByDescending(m => m.EvaluationDate).ToList();

        if (marks.Count == 0)
        {
            return Array.Empty<AdminClassMarkEntry>();
        }

        // Load related entities
        var studentIds = marks.Select(m => m.StudentId).Distinct().ToList();
        var classIds = marks.Select(m => m.ClassId).Distinct().ToList();
        var teacherIds = marks.Where(m => m.TeacherId.HasValue).Select(m => m.TeacherId!.Value).Distinct().ToList();

        var students = await _studentRepository.ListAsync(s => studentIds.Contains(s.Id), cancellationToken);
        var classes = await _classSessionRepository.ListAsync(c => classIds.Contains(c.Id), cancellationToken);
        var teachers = teacherIds.Count > 0
            ? await _teacherRepository.ListAsync(t => teacherIds.Contains(t.Id), cancellationToken)
            : Array.Empty<DomainLayer.Entities.Teacher>();

        var studentDict = students.ToDictionary(s => s.Id);
        var classDict = classes.ToDictionary(c => c.Id);
        var teacherDict = teachers.ToDictionary(t => t.Id);

        // Load topics and disciplines for classes
        var topicIds = classes.Select(c => c.TopicId).Distinct().ToList();
        var topics = await _topicRepository.ListAsync(t => topicIds.Contains(t.Id), cancellationToken);
        var topicDict = topics.ToDictionary(t => t.Id);

        var disciplineIds = topics.Select(t => t.DisciplineId).Distinct().ToList();
        var disciplines = await _disciplineRepository.ListAsync(d => disciplineIds.Contains(d.Id), cancellationToken);
        var disciplineDict = disciplines.ToDictionary(d => d.Id);

        return marks.Select(m =>
        {
            var student = studentDict.GetValueOrDefault(m.StudentId);
            var studentName = student != null ? student.GetFullName() : $"Student {m.StudentId}";

            var classSession = classDict.GetValueOrDefault(m.ClassId);
            var className = classSession?.Name ?? $"Class {m.ClassId}";

            var disciplineName = string.Empty;
            if (classSession != null && topicDict.TryGetValue(classSession.TopicId, out var topic))
            {
                if (disciplineDict.TryGetValue(topic.DisciplineId, out var discipline))
                {
                    disciplineName = discipline.Name;
                }
            }

            var teacherName = m.TeacherId.HasValue && teacherDict.TryGetValue(m.TeacherId.Value, out var teacher)
                ? $"{teacher.LastName} {teacher.FirstName}".Trim()
                : null;

            return new AdminClassMarkEntry(
                m.StudentId,
                studentName,
                m.ClassId,
                className,
                disciplineName,
                m.MarkHundred,
                m.TryNumber,
                m.EvaluationDate,
                m.TeacherId,
                teacherName,
                m.IsBestTry ?? false);
        }).ToList();
    }

    public async Task<IReadOnlyList<AdminDisciplineMarkEntry>> GetDisciplineMarksAsync(
        int? studentId,
        int? disciplineId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default)
    {
        // Load all marks using ListAsync
        var allMarks = await _disciplineMarkRepository.ListAsync(cancellationToken);

        // Apply filters in memory
        var filteredMarks = allMarks.AsEnumerable();

        if (studentId.HasValue)
        {
            filteredMarks = filteredMarks.Where(m => m.StudentId == studentId.Value);
        }

        if (disciplineId.HasValue)
        {
            filteredMarks = filteredMarks.Where(m => m.DisciplineId == disciplineId.Value);
        }

        if (fromDate.HasValue)
        {
            filteredMarks = filteredMarks.Where(m => m.EvaluationDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            filteredMarks = filteredMarks.Where(m => m.EvaluationDate <= toDate.Value);
        }

        var marks = filteredMarks.OrderByDescending(m => m.EvaluationDate).ToList();

        if (marks.Count == 0)
        {
            return Array.Empty<AdminDisciplineMarkEntry>();
        }

        // Load related entities
        var studentIds = marks.Select(m => m.StudentId).Distinct().ToList();
        var disciplineIds = marks.Select(m => m.DisciplineId).Distinct().ToList();
        var teacherIds = marks.Select(m => m.TeacherId).Distinct().ToList();

        var students = await _studentRepository.ListAsync(s => studentIds.Contains(s.Id), cancellationToken);
        var disciplines = await _disciplineRepository.ListAsync(d => disciplineIds.Contains(d.Id), cancellationToken);
        var teachers = await _teacherRepository.ListAsync(t => teacherIds.Contains(t.Id), cancellationToken);

        var studentDict = students.ToDictionary(s => s.Id);
        var disciplineDict = disciplines.ToDictionary(d => d.Id);
        var teacherDict = teachers.ToDictionary(t => t.Id);

        return marks.Select(m =>
        {
            var student = studentDict.GetValueOrDefault(m.StudentId);
            var studentName = student != null ? student.GetFullName() : $"Student {m.StudentId}";

            var discipline = disciplineDict.GetValueOrDefault(m.DisciplineId);
            var disciplineName = discipline?.Name ?? $"Discipline {m.DisciplineId}";

            var teacher = teacherDict.GetValueOrDefault(m.TeacherId);
            var teacherName = teacher != null ? $"{teacher.LastName} {teacher.FirstName}".Trim() : null;

            return new AdminDisciplineMarkEntry(
                m.StudentId,
                studentName,
                m.DisciplineId,
                disciplineName,
                m.MarkHundred,
                m.MarkNational.ToString(),
                m.TryNumber,
                m.EvaluationDate,
                m.TeacherId,
                teacherName,
                m.IsBestTry ?? false);
        }).ToList();
    }
}

