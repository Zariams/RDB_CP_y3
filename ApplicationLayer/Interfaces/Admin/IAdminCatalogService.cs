using ApplicationLayer.DTOs.Admin;

namespace ApplicationLayer.Interfaces.Admin;

public interface IAdminCatalogService
{
    Task<int> CreateDisciplineAsync(CreateDisciplineCommand command, CancellationToken ct = default);
    Task UpdateDisciplineAsync(UpdateDisciplineCommand command, CancellationToken ct = default);
    Task DeleteDisciplineAsync(int disciplineId, CancellationToken ct = default);

    Task<int> CreateTopicAsync(CreateTopicCommand command, CancellationToken ct = default);
    Task UpdateTopicAsync(UpdateTopicCommand command, CancellationToken ct = default);
    Task DeleteTopicAsync(int topicId, CancellationToken ct = default);

    Task<int> CreateClassAsync(CreateClassCommand command, CancellationToken ct = default);
    Task UpdateClassAsync(UpdateClassCommand command, CancellationToken ct = default);
    Task DeleteClassAsync(int classId, CancellationToken ct = default);

    Task<int> AttachClassResourceAsync(AttachClassResourceCommand command, CancellationToken ct = default);
    Task UpdateClassResourceAsync(UpdateClassResourceCommand command, CancellationToken ct = default);
    Task RemoveClassResourceAsync(int classResourceId, CancellationToken ct = default);
}

