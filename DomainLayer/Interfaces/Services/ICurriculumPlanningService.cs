using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Entities;
using DomainLayer.ValueObjects;

namespace DomainLayer.Interfaces.Services;

public interface ICurriculumPlanningService
{
    Task<IReadOnlyList<CurriculumPlanNode>> GetCurriculumAsync(int specialityId, int enrollYear, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CurriculumPlanNode>> GetCurriculumForYearAsync(int enrollYear, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CurriculumPlanNode>> GetFullCurriculumAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CurriculumPlanNode>> GetCurrentSemesterCurriculumAsync(int specialityId, int enrollYear, CancellationToken cancellationToken = default);
    Task<CurriculumPlan> CreateNodeAsync(CurriculumPlanCreateRequest request, CancellationToken cancellationToken = default);
    Task<CurriculumPlan> UpdateNodeAsync(int nodeId, CurriculumPlanUpdateRequest request, CancellationToken cancellationToken = default);
    Task RemoveNodeAsync(int nodeId, CancellationToken cancellationToken = default);
}


