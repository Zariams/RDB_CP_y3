using DomainLayer.Entities;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DomainLayer.Interfaces.Repositories;

public interface IStudentDisciplineMarkRepository : IRepository<StudentDisciplineMark>
{
    Task<IReadOnlyList<StudentDisciplineMark>> GetByStudentAsync(int studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentDisciplineMark>> GetByStudentAndDisciplineAsync(int studentId, int disciplineId, CancellationToken cancellationToken = default);
    Task<StudentDisciplineMark?> GetAsync(int studentId, int disciplineId, byte tryNumber, CancellationToken cancellationToken = default);
    Task<byte> GetNextTryNumberAsync(int studentId, int disciplineId, CancellationToken cancellationToken = default);
}

