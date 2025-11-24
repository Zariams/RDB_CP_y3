using DomainLayer.Entities;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace DomainLayer.Interfaces.Repositories;

public interface IStudentClassMarkRepository : IRepository<StudentClassMark>
{
    Task<StudentClassMark?> GetAsync(int studentId, int classId, byte tryNumber, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentClassMark>> GetByStudentAsync(int studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentClassMark>> GetByStudentAndClassAsync(int studentId, int classId, CancellationToken cancellationToken = default);
    Task<byte> GetNextTryNumberAsync(int studentId, int classId, CancellationToken cancellationToken = default);
}

