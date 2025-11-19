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
}

