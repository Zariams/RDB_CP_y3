using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.ValueObjects;

namespace DomainLayer.Interfaces.Services;

public interface IMarkHistoryService
{
    Task<IReadOnlyList<MarkHistoryEntry>> GetClassMarkHistoryAsync(int studentId, int? classId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MarkHistoryEntry>> GetDisciplineMarkHistoryAsync(int studentId, int? disciplineId, CancellationToken cancellationToken = default);
}

