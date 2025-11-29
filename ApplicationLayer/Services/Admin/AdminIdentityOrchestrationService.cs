using System.Linq;
using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminIdentityOrchestrationService : IAdminIdentityOrchestrationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IUnitOfWork _uow;
    private readonly ITeacherRepository _teacherRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly ILogger<AdminIdentityOrchestrationService> _logger;

    public AdminIdentityOrchestrationService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IUnitOfWork uow,
        ITeacherRepository teacherRepository,
        IStudentRepository studentRepository,
        ILogger<AdminIdentityOrchestrationService> logger)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _uow = uow;
        _teacherRepository = teacherRepository;
        _studentRepository = studentRepository;
        _logger = logger;
    }

    public async Task<string> CreateIdentityUserAsync(CreateUserCommand command, CancellationToken ct = default)
    {
        var user = new ApplicationUser
        {
            UserName = command.UserName ?? command.Email,
            Email = command.Email,
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, command.Password);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to create user: {errors}");
        }

        // Ensure the user ID is available after creation
        if (string.IsNullOrEmpty(user.Id))
        {
            throw new InvalidOperationException("User was created but ID is not available.");
        }

        _logger.LogInformation("Created Identity user {UserId} with email {Email}", user.Id, command.Email);
        return user.Id;
    }

    public async Task EnableUserAsync(string userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            throw new InvalidOperationException($"User with ID {userId} not found.");

        if (await _userManager.IsLockedOutAsync(user))
        {
            await _userManager.SetLockoutEndDateAsync(user, null);
        }

        _logger.LogInformation("Enabled user {UserId}", userId);
    }

    public async Task DisableUserAsync(string userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            throw new InvalidOperationException($"User with ID {userId} not found.");

        await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
        _logger.LogInformation("Disabled user {UserId}", userId);
    }

    public async Task AssignRoleAsync(AssignRoleCommand command, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(command.UserId);
        if (user == null)
            throw new InvalidOperationException($"User with ID {command.UserId} not found.");

        if (!await _roleManager.RoleExistsAsync(command.RoleName))
        {
            await _roleManager.CreateAsync(new IdentityRole(command.RoleName));
        }

        if (!await _userManager.IsInRoleAsync(user, command.RoleName))
        {
            var result = await _userManager.AddToRoleAsync(user, command.RoleName);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to assign role: {errors}");
            }
        }

        _logger.LogInformation("Assigned role {RoleName} to user {UserId}", command.RoleName, command.UserId);
    }

    public async Task RemoveRoleAsync(RemoveRoleCommand command, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(command.UserId);
        if (user == null)
            throw new InvalidOperationException($"User with ID {command.UserId} not found.");

        if (await _userManager.IsInRoleAsync(user, command.RoleName))
        {
            var result = await _userManager.RemoveFromRoleAsync(user, command.RoleName);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to remove role: {errors}");
            }
        }

        _logger.LogInformation("Removed role {RoleName} from user {UserId}", command.RoleName, command.UserId);
    }

    public async Task LinkTeacherToUserAsync(LinkTeacherCommand command, CancellationToken ct = default)
    {
        var teacher = await _teacherRepository.GetByIdAsync(command.TeacherId, ct);
        if (teacher == null)
            throw new InvalidOperationException($"Teacher with ID {command.TeacherId} not found.");

        var user = await _userManager.FindByIdAsync(command.UserId);
        if (user == null)
            throw new InvalidOperationException($"User with ID {command.UserId} not found.");

        user.TeacherId = command.TeacherId;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to link teacher: {errors}");
        }

        _logger.LogInformation("Linked teacher {TeacherId} to user {UserId}", command.TeacherId, command.UserId);
    }

    public async Task UnlinkTeacherFromUserAsync(int teacherId, CancellationToken ct = default)
    {
        var users = _userManager.Users.Where(u => u.TeacherId == teacherId).ToList();
        foreach (var user in users)
        {
            user.TeacherId = null;
            await _userManager.UpdateAsync(user);
        }

        _logger.LogInformation("Unlinked teacher {TeacherId} from all users", teacherId);
    }

    public async Task LinkStudentToUserAsync(LinkStudentCommand command, CancellationToken ct = default)
    {
        var student = await _studentRepository.GetByIdAsync(command.StudentId, ct);
        if (student == null)
            throw new InvalidOperationException($"Student with ID {command.StudentId} not found.");

        // Use FindByIdAsync with cancellation token support
        var user = await _userManager.FindByIdAsync(command.UserId);
        if (user == null)
        {
            // If user not found, wait a moment and try once more (in case of eventual consistency)
            await Task.Delay(100, ct);
            user = await _userManager.FindByIdAsync(command.UserId);
            if (user == null)
                throw new InvalidOperationException($"User with ID {command.UserId} not found. The user may not have been created successfully.");
        }

        user.StudentId = command.StudentId;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to link student: {errors}");
        }

        _logger.LogInformation("Linked student {StudentId} to user {UserId}", command.StudentId, command.UserId);
    }

    public async Task UnlinkStudentFromUserAsync(int studentId, CancellationToken ct = default)
    {
        var users = _userManager.Users.Where(u => u.StudentId == studentId).ToList();
        foreach (var user in users)
        {
            user.StudentId = null;
            await _userManager.UpdateAsync(user);
        }

        _logger.LogInformation("Unlinked student {StudentId} from all users", studentId);
    }

    public async Task<PagedResult<UserDto>> GetUsersAsync(UserQuery? query, CancellationToken ct = default)
    {
        query ??= new UserQuery(null, null, null);

        var queryable = _userManager.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.ToLower();
            queryable = queryable.Where(u =>
                u.Email.ToLower().Contains(searchTerm) ||
                (u.UserName != null && u.UserName.ToLower().Contains(searchTerm)));
        }

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var usersInRole = await _userManager.GetUsersInRoleAsync(query.Role);
            var userIds = usersInRole.Select(u => u.Id).ToList();
            queryable = queryable.Where(u => userIds.Contains(u.Id));
        }

        if (query.IsEnabled.HasValue)
        {
            if (query.IsEnabled.Value)
            {
                queryable = queryable.Where(u => !u.LockoutEnd.HasValue || u.LockoutEnd <= DateTimeOffset.UtcNow);
            }
            else
            {
                queryable = queryable.Where(u => u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.UtcNow);
            }
        }

        var totalCount = queryable.Count();
        var users = queryable
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        var dtos = new List<UserDto>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var teacher = user.TeacherId.HasValue
                ? await _teacherRepository.GetByIdAsync(user.TeacherId.Value, ct)
                : null;
            var student = user.StudentId.HasValue
                ? await _studentRepository.GetByIdAsync(user.StudentId.Value, ct)
                : null;

            dtos.Add(new UserDto(
                user.Id,
                user.Email ?? string.Empty,
                user.UserName,
                !user.LockoutEnd.HasValue || user.LockoutEnd <= DateTimeOffset.UtcNow,
                roles.ToList(),
                user.TeacherId.HasValue ? user.TeacherId.Value.ToString() : null,
                teacher != null ? $"{teacher.LastName} {teacher.FirstName}" : null,
                user.StudentId,
                student != null ? student.GetFullName() : null
            ));
        }

        _logger.LogInformation("Retrieved {Count} users (page {Page}, total {Total})", dtos.Count, query.Page, totalCount);
        return new PagedResult<UserDto>(dtos, totalCount, query.Page, query.PageSize);
    }

    public async Task<UserDetailDto?> GetUserByIdAsync(string userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return null;

        var roles = await _userManager.GetRolesAsync(user);
        var teacher = user.TeacherId.HasValue
            ? await _teacherRepository.GetByIdAsync(user.TeacherId.Value, ct)
            : null;
        var student = user.StudentId.HasValue
            ? await _studentRepository.GetByIdAsync(user.StudentId.Value, ct)
            : null;

        // Note: LastLoginAt is not available in ApplicationUser by default
        // Would need to be added to the entity or tracked separately
        return new UserDetailDto(
            user.Id,
            user.Email ?? string.Empty,
            user.UserName,
            !user.LockoutEnd.HasValue || user.LockoutEnd <= DateTimeOffset.UtcNow,
            roles.ToList(),
            user.TeacherId,
            teacher != null ? $"{teacher.LastName} {teacher.FirstName}" : null,
            user.StudentId,
            student != null ? student.GetFullName() : null,
            null // LastLoginAt not available
        );
    }
}

