using ApplicationLayer.DTOs.Admin;

namespace ApplicationLayer.Interfaces.Admin;

public interface IAdminMarksService
{
    Task<int> RecordOrUpdateClassMarkAsync(AdminRecordClassMarkCommand command, CancellationToken ct = default);
    Task RemoveClassMarkAsync(int studentId, int classId, byte tryNumber, CancellationToken ct = default);
    Task<int> RecordOrUpdateDisciplineMarkAsync(AdminRecordDisciplineMarkCommand command, CancellationToken ct = default);
    Task RemoveDisciplineMarkAsync(int studentId, int disciplineId, byte tryNumber, CancellationToken ct = default);

    // Read operations
    Task<PagedResult<ClassMarkDto>> GetClassMarksAsync(MarkQuery? query, CancellationToken ct = default);
    Task<PagedResult<DisciplineMarkDto>> GetDisciplineMarksAsync(MarkQuery? query, CancellationToken ct = default);
    Task<IReadOnlyList<MarkLogEntryDto>> GetMarkHistoryAsync(int studentId, int? classId, int? disciplineId, CancellationToken ct = default);
}

