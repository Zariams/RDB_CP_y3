using ApplicationLayer.DTOs.Admin;

namespace ApplicationLayer.Interfaces.Admin;

public interface IAdminMarksService
{
    Task<int> RecordOrUpdateClassMarkAsync(AdminRecordClassMarkCommand command, CancellationToken ct = default);
    Task RemoveClassMarkAsync(int studentId, int classId, byte tryNumber, CancellationToken ct = default);
    Task<int> RecordOrUpdateDisciplineMarkAsync(AdminRecordDisciplineMarkCommand command, CancellationToken ct = default);
    Task RemoveDisciplineMarkAsync(int studentId, int disciplineId, byte tryNumber, CancellationToken ct = default);
}

