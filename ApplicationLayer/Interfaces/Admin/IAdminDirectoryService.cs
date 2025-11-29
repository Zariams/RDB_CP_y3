using ApplicationLayer.DTOs.Admin;

namespace ApplicationLayer.Interfaces.Admin;

public interface IAdminDirectoryService
{
    Task<int> CreateStudentAsync(CreateStudentCommand command, CancellationToken ct = default);
    Task UpdateStudentAsync(UpdateStudentCommand command, CancellationToken ct = default);
    Task ExpelStudentAsync(int studentId, DateTime expelledAtUtc, string reason, CancellationToken ct = default);
    Task TransferStudentAsync(TransferStudentCommand command, CancellationToken ct = default);

    Task<int> CreateTeacherAsync(CreateTeacherCommand command, CancellationToken ct = default);
    Task UpdateTeacherAsync(UpdateTeacherCommand command, CancellationToken ct = default);
    Task RemoveTeacherAsync(int teacherId, CancellationToken ct = default);

    // Read operations
    Task<PagedResult<StudentDto>> GetStudentsAsync(StudentQuery? query, CancellationToken ct = default);
    Task<StudentDetailDto?> GetStudentByIdAsync(int studentId, CancellationToken ct = default);
    Task<PagedResult<TeacherDto>> GetTeachersAsync(TeacherQuery? query, CancellationToken ct = default);
    Task<TeacherDetailDto?> GetTeacherByIdAsync(int teacherId, CancellationToken ct = default);
    Task<IReadOnlyList<TeacherDisciplineRoleDto>> GetTeacherDisciplineRolesAsync(int teacherId, CancellationToken ct = default);
}

