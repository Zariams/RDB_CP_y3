using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.ValueObjects;

namespace DomainLayer.Interfaces.Services;

public interface IAdminMarksQueryService
{
    Task<IReadOnlyList<AdminClassMarkEntry>> GetClassMarksAsync(
        int? studentId,
        int? classId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdminDisciplineMarkEntry>> GetDisciplineMarksAsync(
        int? studentId,
        int? disciplineId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken = default);
}

