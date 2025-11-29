using DomainLayer.ValueObjects;

namespace DomainLayer.Interfaces.Services;

public interface IAdminDirectoryService
{
    Task<IReadOnlyList<AdminStudentEntry>> SearchStudentsAsync(
        string? searchTerm,
        int? groupId,
        int? specialityId,
        int? enrollYear,
        CancellationToken cancellationToken = default);

    Task<AdminStudentDetail?> GetStudentDetailAsync(
        int studentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdminTeacherEntry>> SearchTeachersAsync(
        string? searchTerm,
        CancellationToken cancellationToken = default);

    Task<AdminTeacherDetail?> GetTeacherDetailAsync(
        int teacherId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdminTeacherDisciplineRole>> GetTeacherDisciplineRolesAsync(
        int teacherId,
        CancellationToken cancellationToken = default);
}

