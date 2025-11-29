using System.Linq;
using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Entities;
using DomainLayer.Events;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using Microsoft.Extensions.Logging;
using IAdminDirectoryService = ApplicationLayer.Interfaces.Admin.IAdminDirectoryService;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminDirectoryService : IAdminDirectoryService
{
    private readonly IUnitOfWork _uow;
    private readonly IDomainEventDispatcher _eventDispatcher;
    private readonly DomainLayer.Interfaces.Services.IAdminDirectoryService _domainAdminDirectoryService;
    private readonly IIdentityQueryService _identityQueryService;
    private readonly ILogger<AdminDirectoryService> _logger;

    public AdminDirectoryService(
        IUnitOfWork uow,
        IDomainEventDispatcher eventDispatcher,
        DomainLayer.Interfaces.Services.IAdminDirectoryService domainAdminDirectoryService,
        IIdentityQueryService identityQueryService,
        ILogger<AdminDirectoryService> logger)
    {
        _uow = uow;
        _eventDispatcher = eventDispatcher;
        _domainAdminDirectoryService = domainAdminDirectoryService;
        _identityQueryService = identityQueryService;
        _logger = logger;
    }

    public async Task<int> CreateStudentAsync(CreateStudentCommand command, CancellationToken ct = default)
    {
        var student = new DomainLayer.Entities.Student
        {
            FirstName = command.FirstName,
            LastName = command.LastName,
            MiddleName = command.MiddleName,
            PhoneNumber = command.PhoneNumber,
            Email = command.Email,
            GroupId = command.GroupId,
            StudentTicketNumber = command.StudentTicketNumber,
            EnrollYear = command.EnrollYear,
            SpecialityId = command.SpecialityId,
            Gender = command.Gender != null ? Gender.From(command.Gender) : null
        };

        await _uow.Students.AddAsync(student, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new StudentEnrolledEvent(student.Id, command.GroupId, DateTime.UtcNow), ct);

        _logger.LogInformation("Created student {StudentId} ({Name})", student.Id, student.GetFullName());
        return student.Id;
    }

    public async Task UpdateStudentAsync(UpdateStudentCommand command, CancellationToken ct = default)
    {
        var student = await _uow.Students.GetByIdAsync(command.Id, ct);
        if (student == null)
            throw new InvalidOperationException($"Student with ID {command.Id} not found.");

        student.FirstName = command.FirstName;
        student.LastName = command.LastName;
        student.MiddleName = command.MiddleName;
        student.PhoneNumber = command.PhoneNumber;
        student.Email = command.Email;
        student.GroupId = command.GroupId;
        student.StudentTicketNumber = command.StudentTicketNumber;
        student.SpecialityId = command.SpecialityId;
        if (command.Gender != null)
        {
            student.Gender = Gender.From(command.Gender);
        }

        await _uow.Students.UpdateAsync(student, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new StudentUpdatedEvent(student.Id, DateTime.UtcNow), ct);

        _logger.LogInformation("Updated student {StudentId}", command.Id);
    }

    public async Task ExpelStudentAsync(int studentId, DateTime expelledAtUtc, string reason, CancellationToken ct = default)
    {
        var student = await _uow.Students.GetByIdAsync(studentId, ct);
        if (student == null)
            throw new InvalidOperationException($"Student with ID {studentId} not found.");

        var groupId = student.GroupId;
        await _eventDispatcher.DispatchAsync(
            new StudentExpelledEvent(studentId, groupId, reason, DateTime.UtcNow), ct);

        _logger.LogInformation("Expelled student {StudentId} at {Date}", studentId, expelledAtUtc);
    }

    public async Task TransferStudentAsync(TransferStudentCommand command, CancellationToken ct = default)
    {
        var student = await _uow.Students.GetByIdAsync(command.StudentId, ct);
        if (student == null)
            throw new InvalidOperationException($"Student with ID {command.StudentId} not found.");

        var oldGroupId = student.GroupId;
        var oldSpecialityId = student.SpecialityId;

        student.GroupId = command.NewGroupId;
        student.SpecialityId = command.NewSpecialityId;

        await _uow.Students.UpdateAsync(student, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new StudentTransferredEvent(command.StudentId, oldGroupId, command.NewGroupId, DateTime.UtcNow), ct);

        _logger.LogInformation("Transferred student {StudentId} from group {OldGroup} to {NewGroup}", command.StudentId, oldGroupId, command.NewGroupId);
    }

    public async Task<int> CreateTeacherAsync(CreateTeacherCommand command, CancellationToken ct = default)
    {
        var teacher = new DomainLayer.Entities.Teacher
        {
            FirstName = command.FirstName,
            MiddleName = command.MiddleName,
            LastName = command.LastName,
            Phone = command.Phone,
            Email = command.Email
        };

        await _uow.Teachers.AddAsync(teacher, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new TeacherCreatedEvent(teacher, DateTime.UtcNow), ct);

        _logger.LogInformation("Created teacher {TeacherId} ({Name})", teacher.Id, $"{teacher.LastName} {teacher.FirstName}");
        return teacher.Id;
    }

    public async Task UpdateTeacherAsync(UpdateTeacherCommand command, CancellationToken ct = default)
    {
        var teacher = await _uow.Teachers.GetByIdAsync(command.Id, ct);
        if (teacher == null)
            throw new InvalidOperationException($"Teacher with ID {command.Id} not found.");

        teacher.FirstName = command.FirstName;
        teacher.MiddleName = command.MiddleName;
        teacher.LastName = command.LastName;
        teacher.Phone = command.Phone;
        teacher.Email = command.Email;

        await _uow.Teachers.UpdateAsync(teacher, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new TeacherUpdatedEvent(teacher, DateTime.UtcNow), ct);

        _logger.LogInformation("Updated teacher {TeacherId}", command.Id);
    }

    public async Task RemoveTeacherAsync(int teacherId, CancellationToken ct = default)
    {
        var teacher = await _uow.Teachers.GetByIdAsync(teacherId, ct);
        if (teacher == null)
            throw new InvalidOperationException($"Teacher with ID {teacherId} not found.");

        await _uow.Teachers.RemoveAsync(teacher, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new TeacherRemovedEvent(teacher, DateTime.UtcNow), ct);

        _logger.LogInformation("Removed teacher {TeacherId}", teacherId);
    }

    public async Task<PagedResult<StudentDto>> GetStudentsAsync(StudentQuery? query, CancellationToken ct = default)
    {
        query ??= new StudentQuery(null, null, null, null);

        // Use domain service to get filtered students
        var students = await _domainAdminDirectoryService.SearchStudentsAsync(
            query.SearchTerm,
            query.GroupId,
            query.SpecialityId,
            query.EnrollYear,
            ct);

        var totalCount = students.Count;
        var pagedStudents = students
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        // Get linked user IDs
        var studentIds = pagedStudents.Select(s => s.Id).ToList();
        var linkedUserDict = await _identityQueryService.GetLinkedStudentUserIdsAsync(studentIds, ct);

        var dtos = pagedStudents.Select(s => new StudentDto(
            s.Id,
            s.FirstName,
            s.LastName,
            s.MiddleName,
            s.PhoneNumber,
            s.Email,
            s.StudentTicketNumber,
            s.GroupId,
            s.GroupName,
            s.SpecialityId,
            s.SpecialityName,
            s.EnrollYear,
            s.Gender,
            s.AverageScore,
            s.ScoreCount
        )).ToList();

        _logger.LogInformation("Retrieved {Count} students (page {Page}, total {Total})", dtos.Count, query.Page, totalCount);
        return new PagedResult<StudentDto>(dtos, totalCount, query.Page, query.PageSize);
    }

    public async Task<StudentDetailDto?> GetStudentByIdAsync(int studentId, CancellationToken ct = default)
    {
        // Use domain service to get student detail
        var student = await _domainAdminDirectoryService.GetStudentDetailAsync(studentId, ct);

        if (student == null)
            return null;

        // Get linked user ID if exists
        var linkedUserId = await _identityQueryService.GetLinkedStudentUserIdAsync(studentId, ct);

        return new StudentDetailDto(
            student.Id,
            student.FirstName,
            student.LastName,
            student.MiddleName,
            student.PhoneNumber,
            student.Email,
            student.StudentTicketNumber,
            student.GroupId,
            student.GroupName,
            student.SpecialityId,
            student.SpecialityName,
            student.EnrollYear,
            student.Gender,
            student.AverageScore,
            student.ScoreCount,
            linkedUserId
        );
    }

    public async Task<PagedResult<TeacherDto>> GetTeachersAsync(TeacherQuery? query, CancellationToken ct = default)
    {
        query ??= new TeacherQuery(null);

        // Use domain service to get filtered teachers
        var teachers = await _domainAdminDirectoryService.SearchTeachersAsync(query.SearchTerm, ct);

        var totalCount = teachers.Count;
        var pagedTeachers = teachers
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        // Get linked user IDs
        var teacherIds = pagedTeachers.Select(t => t.Id).ToList();
        var linkedUserDict = await _identityQueryService.GetLinkedTeacherUserIdsAsync(teacherIds, ct);

        var dtos = pagedTeachers.Select(t => new TeacherDto(
            t.Id,
            t.FirstName,
            t.MiddleName,
            t.LastName,
            t.Phone,
            t.Email,
            linkedUserDict.GetValueOrDefault(t.Id)
        )).ToList();

        _logger.LogInformation("Retrieved {Count} teachers (page {Page}, total {Total})", dtos.Count, query.Page, totalCount);
        return new PagedResult<TeacherDto>(dtos, totalCount, query.Page, query.PageSize);
    }

    public async Task<TeacherDetailDto?> GetTeacherByIdAsync(int teacherId, CancellationToken ct = default)
    {
        // Use domain service to get teacher detail
        var teacher = await _domainAdminDirectoryService.GetTeacherDetailAsync(teacherId, ct);
        if (teacher == null)
            return null;

        // Get linked user ID if exists
        var linkedUserId = await _identityQueryService.GetLinkedTeacherUserIdAsync(teacherId, ct);

        // Get discipline roles
        var disciplineRoles = await GetTeacherDisciplineRolesAsync(teacherId, ct);

        return new TeacherDetailDto(
            teacher.Id,
            teacher.FirstName,
            teacher.MiddleName,
            teacher.LastName,
            teacher.Phone,
            teacher.Email,
            linkedUserId,
            disciplineRoles
        );
    }

    public async Task<IReadOnlyList<TeacherDisciplineRoleDto>> GetTeacherDisciplineRolesAsync(int teacherId, CancellationToken ct = default)
    {
        // Use domain service to get discipline roles
        var roles = await _domainAdminDirectoryService.GetTeacherDisciplineRolesAsync(teacherId, ct);

        return roles.Select(r => new TeacherDisciplineRoleDto(
            r.DisciplineId,
            r.DisciplineName,
            r.Role
        )).ToList();
    }
}

