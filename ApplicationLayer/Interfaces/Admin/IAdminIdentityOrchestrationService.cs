using ApplicationLayer.DTOs.Admin;

namespace ApplicationLayer.Interfaces.Admin;

public interface IAdminIdentityOrchestrationService
{
    Task<string> CreateIdentityUserAsync(CreateUserCommand command, CancellationToken ct = default);
    Task EnableUserAsync(string userId, CancellationToken ct = default);
    Task DisableUserAsync(string userId, CancellationToken ct = default);
    Task AssignRoleAsync(AssignRoleCommand command, CancellationToken ct = default);
    Task RemoveRoleAsync(RemoveRoleCommand command, CancellationToken ct = default);
    Task LinkTeacherToUserAsync(LinkTeacherCommand command, CancellationToken ct = default);
    Task UnlinkTeacherFromUserAsync(int teacherId, CancellationToken ct = default);
    Task LinkStudentToUserAsync(LinkStudentCommand command, CancellationToken ct = default);
    Task UnlinkStudentFromUserAsync(int studentId, CancellationToken ct = default);

    // Read operations
    Task<PagedResult<UserDto>> GetUsersAsync(UserQuery? query, CancellationToken ct = default);
    Task<UserDetailDto?> GetUserByIdAsync(string userId, CancellationToken ct = default);
}

