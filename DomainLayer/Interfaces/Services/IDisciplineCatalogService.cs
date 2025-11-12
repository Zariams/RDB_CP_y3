using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Entities;
using DomainLayer.ValueObjects;

namespace DomainLayer.Interfaces.Services;

public interface IDisciplineCatalogService
{
    Task<Discipline> CreateDisciplineAsync(DisciplineCreateRequest request, CancellationToken cancellationToken = default);
    Task<Discipline> UpdateDisciplineAsync(int disciplineId, DisciplineUpdateRequest request, CancellationToken cancellationToken = default);
    Task DeleteDisciplineAsync(int disciplineId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DisciplineSummary>> GetDisciplinesAsync(DisciplineSearchCriteria criteria, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StudentSemesterDiscipline>> GetCurrentSemesterDisciplinesAsync(int studentId, DateTime? referenceDate = null, CancellationToken cancellationToken = default);
    Task<Discipline?> GetDisciplineAsync(int disciplineId, CancellationToken cancellationToken = default);
}


