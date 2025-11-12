using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Entities;
using DomainLayer.ValueObjects;

namespace DomainLayer.Interfaces.Services;

public interface ITeacherRosterService
{
    Task<Teacher> CreateTeacherAsync(TeacherCreateRequest request, CancellationToken cancellationToken = default);
    Task<Teacher> UpdateTeacherAsync(int teacherId, TeacherUpdateRequest request, CancellationToken cancellationToken = default);
    Task RemoveTeacherAsync(int teacherId, CancellationToken cancellationToken = default);
    Task<Teacher> GetTeacherAsync(int teacherId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeacherSummary>> ListTeachersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TeacherSummary>> SearchTeachersAsync(string searchTerm, int limit = 20, CancellationToken cancellationToken = default);
}

