using System.Linq;
using DomainLayer.Entities;
using DomainLayer.Interfaces.Repositories;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;

namespace DomainLayer.Services;

public class AdminDirectoryService : IAdminDirectoryService
{
    private readonly IStudentRepository _studentRepository;
    private readonly ITeacherRepository _teacherRepository;
    private readonly ITeacherDisciplineRoleRepository _teacherDisciplineRoleRepository;
    private readonly IDisciplineRepository _disciplineRepository;
    private readonly IUniversityOrganizationRepository _organizationRepository;

    public AdminDirectoryService(
        IStudentRepository studentRepository,
        ITeacherRepository teacherRepository,
        ITeacherDisciplineRoleRepository teacherDisciplineRoleRepository,
        IDisciplineRepository disciplineRepository,
        IUniversityOrganizationRepository organizationRepository)
    {
        _studentRepository = studentRepository;
        _teacherRepository = teacherRepository;
        _teacherDisciplineRoleRepository = teacherDisciplineRoleRepository;
        _disciplineRepository = disciplineRepository;
        _organizationRepository = organizationRepository;
    }

    public async Task<IReadOnlyList<AdminStudentEntry>> SearchStudentsAsync(
        string? searchTerm,
        int? groupId,
        int? specialityId,
        int? enrollYear,
        CancellationToken cancellationToken = default)
    {
        // Load all students using ListAsync (which uses raw SQL with AES_DECRYPT)
        var allStudents = await _studentRepository.ListAsync(cancellationToken);
        
        // Load organizations separately
        var allOrgs = await _organizationRepository.ListAsync(cancellationToken);
        var orgDict = allOrgs.ToDictionary(o => o.Id);

        // Apply filters in memory
        var filteredStudents = allStudents.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var searchTermLower = searchTerm.ToLower();
            filteredStudents = filteredStudents.Where(s =>
                s.FirstName.ToLower().Contains(searchTermLower) ||
                s.LastName.ToLower().Contains(searchTermLower) ||
                (s.MiddleName != null && s.MiddleName.ToLower().Contains(searchTermLower)) ||
                (s.Email != null && s.Email.ToLower().Contains(searchTermLower)) ||
                (s.StudentTicketNumber != null && s.StudentTicketNumber.ToLower().Contains(searchTermLower)));
        }

        if (groupId.HasValue)
        {
            filteredStudents = filteredStudents.Where(s => s.GroupId == groupId.Value);
        }

        if (specialityId.HasValue)
        {
            filteredStudents = filteredStudents.Where(s => s.SpecialityId == specialityId.Value);
        }

        if (enrollYear.HasValue)
        {
            filteredStudents = filteredStudents.Where(s => s.EnrollYear == enrollYear.Value);
        }

        return filteredStudents.Select(s =>
        {
            var group = orgDict.ContainsKey(s.GroupId) ? orgDict[s.GroupId] : null;
            var speciality = s.SpecialityId.HasValue && orgDict.ContainsKey(s.SpecialityId.Value) ? orgDict[s.SpecialityId.Value] : null;

            return new AdminStudentEntry(
                s.Id,
                s.FirstName,
                s.LastName,
                s.MiddleName,
                s.PhoneNumber,
                s.Email,
                s.StudentTicketNumber,
                s.GroupId,
                group?.Name,
                s.SpecialityId,
                speciality?.Name,
                s.EnrollYear,
                s.Gender?.Value,
                s.AverageScore,
                s.ScoreCount
            );
        }).ToList();
    }

    public async Task<AdminStudentDetail?> GetStudentDetailAsync(
        int studentId,
        CancellationToken cancellationToken = default)
    {
        // Use GetByIdAsync which uses raw SQL with AES_DECRYPT
        var student = await _studentRepository.GetByIdAsync(studentId, cancellationToken);
        
        if (student == null)
        {
            return null;
        }

        // Load organizations separately
        var group = student.GroupId != 0 ? await _organizationRepository.GetByIdAsync(student.GroupId, cancellationToken) : null;
        var speciality = student.SpecialityId.HasValue 
            ? await _organizationRepository.GetByIdAsync(student.SpecialityId.Value, cancellationToken) 
            : null;

        return new AdminStudentDetail(
            student.Id,
            student.FirstName,
            student.LastName,
            student.MiddleName,
            student.PhoneNumber,
            student.Email,
            student.StudentTicketNumber,
            student.GroupId,
            group?.Name,
            student.SpecialityId,
            speciality?.Name,
            student.EnrollYear,
            student.Gender?.Value,
            student.AverageScore,
            student.ScoreCount
        );
    }

    public async Task<IReadOnlyList<AdminTeacherEntry>> SearchTeachersAsync(
        string? searchTerm,
        CancellationToken cancellationToken = default)
    {
        // Load all teachers using ListAsync
        var allTeachers = await _teacherRepository.ListAsync(cancellationToken);

        // Apply filters in memory
        var filteredTeachers = allTeachers.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var searchTermLower = searchTerm.ToLower();
            filteredTeachers = filteredTeachers.Where(t =>
                t.FirstName.ToLower().Contains(searchTermLower) ||
                (t.MiddleName != null && t.MiddleName.ToLower().Contains(searchTermLower)) ||
                t.LastName.ToLower().Contains(searchTermLower) ||
                (t.Email != null && t.Email.ToLower().Contains(searchTermLower)));
        }

        return filteredTeachers.Select(t => new AdminTeacherEntry(
            t.Id,
            t.FirstName,
            t.MiddleName,
            t.LastName,
            t.Phone,
            t.Email
        )).ToList();
    }

    public async Task<AdminTeacherDetail?> GetTeacherDetailAsync(
        int teacherId,
        CancellationToken cancellationToken = default)
    {
        // Use GetByIdAsync
        var teacher = await _teacherRepository.GetByIdAsync(teacherId, cancellationToken);
        
        if (teacher == null)
        {
            return null;
        }

        return new AdminTeacherDetail(
            teacher.Id,
            teacher.FirstName,
            teacher.MiddleName,
            teacher.LastName,
            teacher.Phone,
            teacher.Email
        );
    }

    public async Task<IReadOnlyList<AdminTeacherDisciplineRole>> GetTeacherDisciplineRolesAsync(
        int teacherId,
        CancellationToken cancellationToken = default)
    {
        // Load all roles using ListAsync with predicate
        var allRoles = await _teacherDisciplineRoleRepository.ListAsync(
            r => r.TeacherId == teacherId,
            cancellationToken);

        // Load all disciplines to get names
        var allDisciplines = await _disciplineRepository.ListAsync(cancellationToken);
        var disciplineDict = allDisciplines.ToDictionary(d => d.Id);

        return allRoles.Select(r => new AdminTeacherDisciplineRole(
            r.DisciplineId,
            disciplineDict.ContainsKey(r.DisciplineId) ? disciplineDict[r.DisciplineId].Name : string.Empty,
            r.Role.ToString()
        )).ToList();
    }
}

