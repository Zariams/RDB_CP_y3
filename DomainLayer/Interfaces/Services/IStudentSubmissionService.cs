using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Entities;
using DomainLayer.ValueObjects;

namespace DomainLayer.Interfaces.Services;

public interface IStudentSubmissionService
{
    Task<StudentSubmission> CreateSubmissionAsync(StudentSubmissionCreateRequest request, CancellationToken cancellationToken = default);
    Task<StudentSubmission> UpdateSubmissionAsync(int submissionId, StudentSubmissionUpdateRequest request, CancellationToken cancellationToken = default);
    Task RemoveSubmissionAsync(int submissionId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentSubmissionSummary>> GetSubmissionsByClassAsync(int classId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentSubmissionSummary>> GetSubmissionsByClassForStudentAsync(int classId, int studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentSubmissionSummary>> GetSubmissionsByStudentAsync(int studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentSubmissionSummary>> GetSubmissionsByDisciplineAsync(int disciplineId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentSubmissionSummary>> GetSubmissionsByDisciplineForStudentAsync(int disciplineId, int studentId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentSubmissionSummary>> GetGradePendingSubmissionsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentSubmissionSummary>> GetGradePendingSubmissionsByClassAsync(int classId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentSubmissionSummary>> GetGradePendingSubmissionsByDisciplineAsync(int disciplineId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentSubmissionSummary>> GetGradePendingSubmissionsByStudentAsync(int studentId, CancellationToken cancellationToken = default);

    Task<SubmissionProgressSummary> GetSubmissionProgressForClassAsync(int classId, CancellationToken cancellationToken = default);
    Task<SubmissionProgressSummary> GetSubmissionProgressForDisciplineAsync(int disciplineId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClassAssignmentSummary>> GetPendingClassesForStudentAsync(int studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ClassAssignmentSummary>> GetPendingClassesForStudentByDisciplineAsync(int studentId, int disciplineId, CancellationToken cancellationToken = default);
    
    Task<IReadOnlyList<int>> GetEnrolledStudentIdsAsync(int disciplineId, CancellationToken cancellationToken = default);
}


