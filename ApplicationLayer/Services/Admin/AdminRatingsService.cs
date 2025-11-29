using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using InfrastructureLayer.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminRatingsService : IAdminRatingsService
{
    private readonly IUnitOfWork _uow;
    private readonly ICsvExportService _csvExportService;
    private readonly IXlsExportService _xlsExportService;
    private readonly ICurriculumPlanningService _curriculumPlanningService;
    private readonly ILogger<AdminRatingsService> _logger;

    public AdminRatingsService(
        IUnitOfWork uow,
        ICsvExportService csvExportService,
        IXlsExportService xlsExportService,
        ICurriculumPlanningService curriculumPlanningService,
        ILogger<AdminRatingsService> logger)
    {
        _uow = uow;
        _csvExportService = csvExportService;
        _xlsExportService = xlsExportService;
        _curriculumPlanningService = curriculumPlanningService;
        _logger = logger;
    }

    public async Task<IReadOnlyList<StudentRatingDto>> GetRatingsAsync(RatingQuery query, CancellationToken ct = default)
    {
        // Load all students using ListAsync which handles decryption properly
        // This avoids using Query() which would try to load encrypted fields
        var allStudents = await _uow.Students.ListAsync(ct);
        
        // Load organizations separately - await sequentially
        var allOrgs = await _uow.UniversityOrganizations.ListAsync(ct);
        var orgDict = allOrgs.ToDictionary(o => o.Id);

        // Apply filters in memory to avoid Query() on encrypted fields
        var filteredStudents = allStudents.AsEnumerable();

        if (query.GroupId.HasValue)
        {
            filteredStudents = filteredStudents.Where(s => s.GroupId == query.GroupId.Value);
        }

        if (query.SpecialityId.HasValue)
        {
            filteredStudents = filteredStudents.Where(s => s.SpecialityId == query.SpecialityId.Value);
        }

        if (query.FacultyId.HasValue)
        {
            // Build a set of all organization IDs that belong to this faculty (recursively)
            // Hierarchy: Faculty -> Department -> Speciality -> Group
            var facultyOrgIds = new HashSet<int> { query.FacultyId.Value };
            var toProcess = new Queue<int>();
            toProcess.Enqueue(query.FacultyId.Value);
            
            while (toProcess.Count > 0)
            {
                var currentId = toProcess.Dequeue();
                var children = allOrgs.Where(o => o.ParentId == currentId).ToList();
                foreach (var child in children)
                {
                    if (facultyOrgIds.Add(child.Id))
                    {
                        toProcess.Enqueue(child.Id);
                    }
                }
            }
            
            // Get all speciality IDs that belong to the faculty (directly or through departments)
            var specialityIds = allOrgs
                .Where(o => facultyOrgIds.Contains(o.Id) && o.Type == UniversityOrganizationType.Speciality)
                .Select(o => o.Id)
                .ToHashSet();
            
            // Get all group IDs that belong to the faculty
            var groupIds = allOrgs
                .Where(o => facultyOrgIds.Contains(o.Id) && o.Type == UniversityOrganizationType.Group)
                .Select(o => o.Id)
                .ToHashSet();
            
            // Filter students by either speciality or group
            filteredStudents = filteredStudents.Where(s => 
                (s.SpecialityId.HasValue && specialityIds.Contains(s.SpecialityId.Value)) ||
                groupIds.Contains(s.GroupId));
        }

        if (query.Course.HasValue)
        {
            // Filter by enroll year (assuming course = current year - enroll year + 1)
            var currentYear = DateTime.Now.Year;
            var targetEnrollYear = currentYear - query.Course.Value + 1;
            filteredStudents = filteredStudents.Where(s => s.EnrollYear == targetEnrollYear);
        }

        var students = filteredStudents.ToList();

        if (students.Count == 0)
        {
            return Array.Empty<StudentRatingDto>();
        }

        // Load discipline marks if we need to filter by semester
        var allDisciplineMarks = query.CurrentSemesterOnly 
            ? await _uow.StudentDisciplineMarks.ListAsync(ct)
            : null;

        // Build a dictionary of current semester discipline IDs per student
        // Following the database procedure logic: join curriculumplan with student on SpecialityId and EnrollYear,
        // filter by current semester, then match with studentdisciplinemark by DisciplineId
        var studentDisciplineMap = new Dictionary<int, HashSet<int>>();
        
        if (query.CurrentSemesterOnly && allDisciplineMarks != null)
        {
            // Load all curriculum plans
            var allCurriculumPlans = await _uow.CurriculumPlans.ListAsync(ct);
            
            // Build semester filter based on current date (matching database procedure logic)
            var currentDate = DateTime.UtcNow;
            var currentMonth = currentDate.Month;
            var currentYear = currentDate.Year;
            var isAutumn = currentMonth >= 9 || currentMonth <= 1;
            
            // For each student, find current semester disciplines
            foreach (var student in students.Where(s => s.SpecialityId.HasValue))
            {
                var courseNumber = currentYear - student.EnrollYear + 1;
                var courseNumberStr = courseNumber.ToString();
                
                // Find current semester nodes (matching database logic)
                var currentSemesterIds = allCurriculumPlans
                    .Where(cp => cp.Type == CurriculumPlanType.Semester 
                        && cp.EnrollYear == student.EnrollYear
                        && (cp.Name ?? string.Empty).StartsWith(courseNumberStr, StringComparison.OrdinalIgnoreCase)
                        && ((isAutumn && (cp.Name ?? string.Empty).Contains("Осінній", StringComparison.OrdinalIgnoreCase))
                            || (!isAutumn && (cp.Name ?? string.Empty).Contains("Весняний", StringComparison.OrdinalIgnoreCase))))
                    .Select(cp => cp.Id)
                    .ToList();
                
                if (currentSemesterIds.Count > 0)
                {
                    // Find discipline plans in current semester for this student's speciality
                    var disciplineIds = allCurriculumPlans
                        .Where(cp => cp.Type == CurriculumPlanType.Discipline
                            && cp.SpecialityId == student.SpecialityId
                            && cp.EnrollYear == student.EnrollYear
                            && cp.ParentId.HasValue
                            && currentSemesterIds.Contains(cp.ParentId.Value)
                            && cp.DisciplineId.HasValue)
                        .Select(cp => cp.DisciplineId!.Value)
                        .ToHashSet();
                    
                    if (disciplineIds.Count > 0)
                    {
                        studentDisciplineMap[student.Id] = disciplineIds;
                    }
                }
            }
        }

        var ratings = students.Select(s =>
        {
            var group = orgDict.ContainsKey(s.GroupId) ? orgDict[s.GroupId] : null;
            var speciality = s.SpecialityId.HasValue && orgDict.ContainsKey(s.SpecialityId.Value) ? orgDict[s.SpecialityId.Value] : null;

            var faculty = group?.ParentId.HasValue == true && orgDict.ContainsKey(group.ParentId.Value) 
                ? orgDict[group.ParentId.Value] 
                : null;
            var facultyParent = faculty?.ParentId.HasValue == true && orgDict.ContainsKey(faculty.ParentId.Value)
                ? orgDict[faculty.ParentId.Value]
                : null;

            double averageScore;
            
            if (query.CurrentSemesterOnly && allDisciplineMarks != null)
            {
                // Calculate average from current semester discipline marks only
                // Match database procedure: join studentdisciplinemark with curriculumplan by DisciplineId
                if (studentDisciplineMap.TryGetValue(s.Id, out var disciplineIds) && disciplineIds.Count > 0)
                {
                    var semesterMarks = allDisciplineMarks
                        .Where(m => m.StudentId == s.Id 
                            && m.IsBestTry == true 
                            && disciplineIds.Contains(m.DisciplineId))
                        .ToList();
                    
                    if (semesterMarks.Count > 0)
                    {
                        averageScore = semesterMarks.Average(m => m.MarkHundred);
                    }
                    else
                    {
                        averageScore = 0;
                    }
                }
                else
                {
                    averageScore = 0;
                }
            }
            else
            {
                // Use stored average score (all semesters)
                averageScore = s.AverageScore ?? 0;
            }

            var markHundred = (byte)Math.Round(averageScore, MidpointRounding.AwayFromZero);
            var markNational = ToNationalMark(averageScore);

            return new StudentRatingDto(
                s.Id,
                s.GetFullName(),
                s.GroupId,
                group?.Name,
                s.SpecialityId,
                speciality?.Name,
                facultyParent?.Id,
                facultyParent?.Name,
                markHundred,
                markNational,
                null // AverageScore is the same as MarkHundred, so set to null
            );
        })
        .OrderByDescending(r => r.MarkHundred)
        .ToList();

        _logger.LogInformation("Retrieved {Count} ratings", ratings.Count);
        return ratings;
    }

    private static string ToNationalMark(double score)
    {
        if (score >= 90)
        {
            return "Відмінно";
        }

        if (score >= 75)
        {
            return "Добре";
        }

        if (score >= 60)
        {
            return "Задовільно";
        }

        if (score >= 50)
        {
            return "Незадовільно";
        }

        return "Незараховано";
    }

    public async Task<ExportResult> ExportRatingsCsvAsync(RatingQuery query, CancellationToken ct = default)
    {
        var ratings = await GetRatingsAsync(query, ct);
        // Map to export DTO without AverageScore
        var exportRatings = ratings.Select(r => new StudentRatingExportDto(
            r.StudentId,
            r.StudentName,
            r.GroupId,
            r.GroupName,
            r.SpecialityId,
            r.SpecialityName,
            r.FacultyId,
            r.FacultyName,
            r.MarkHundred,
            r.MarkNational));
        var fileNameBase = $"ratings_{DateTime.UtcNow:yyyyMMdd_HHmmss}";
        return await _csvExportService.ExportAsync(exportRatings, fileNameBase, ct);
    }

    public async Task<ExportResult> ExportRatingsExcelAsync(RatingQuery query, CancellationToken ct = default)
    {
        var ratings = await GetRatingsAsync(query, ct);
        // Map to export DTO without AverageScore
        var exportRatings = ratings.Select(r => new StudentRatingExportDto(
            r.StudentId,
            r.StudentName,
            r.GroupId,
            r.GroupName,
            r.SpecialityId,
            r.SpecialityName,
            r.FacultyId,
            r.FacultyName,
            r.MarkHundred,
            r.MarkNational));
        var fileNameBase = $"ratings_{DateTime.UtcNow:yyyyMMdd_HHmmss}";
        return await _xlsExportService.ExportAsync(exportRatings, fileNameBase, ct);
    }
}

