using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Entities;
using DomainLayer.ValueObjects;

namespace DomainLayer.Interfaces.Services;

public interface IStudentAssessmentService
{
    Task<IReadOnlyList<StudentClassMark>> GetClassMarksAsync(int studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentClassMark>> GetClassMarksByClassAsync(int studentId, int classId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentDisciplineMark>> GetDisciplineMarksAsync(int studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentDisciplineMark>> GetDisciplineMarksByDisciplineAsync(int studentId, int disciplineId, CancellationToken cancellationToken = default);
    Task<StudentClassMark> RecordClassMarkAsync(StudentClassMarkCreateRequest request, CancellationToken cancellationToken = default);
    Task<StudentClassMark> UpdateClassMarkAsync(StudentClassMarkUpdateRequest request, CancellationToken cancellationToken = default);
    Task RemoveClassMarkAsync(StudentClassMarkKey key, CancellationToken cancellationToken = default);
    Task<StudentDisciplineMark> RecordDisciplineMarkAsync(StudentDisciplineMarkCreateRequest request, CancellationToken cancellationToken = default);
    Task<StudentDisciplineMark> UpdateDisciplineMarkAsync(StudentDisciplineMarkUpdateRequest request, CancellationToken cancellationToken = default);
    Task RemoveDisciplineMarkAsync(StudentDisciplineMarkKey key, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentRatingEntry>> BuildOrganizationRatingAsync(int organizationId, bool includeDescendants, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentRatingEntry>> BuildDisciplineRatingAsync(int disciplineId, CancellationToken cancellationToken = default);
}

