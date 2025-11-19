using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Repositories;
using InfrastructureLayer.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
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

        var user = await _userManager.FindByIdAsync(command.UserId);
        if (user == null)
            throw new InvalidOperationException($"User with ID {command.UserId} not found.");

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
}

