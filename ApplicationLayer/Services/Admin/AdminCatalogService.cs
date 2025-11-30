using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminCatalogService : IAdminCatalogService
{
    private readonly IUnitOfWork _uow;
    private readonly IDisciplineCatalogService _disciplineCatalogService;
    private readonly IDisciplineContentService _disciplineContentService;
    private readonly ILogger<AdminCatalogService> _logger;

    public AdminCatalogService(
        IUnitOfWork uow,
        IDisciplineCatalogService disciplineCatalogService,
        IDisciplineContentService disciplineContentService,
        ILogger<AdminCatalogService> logger)
    {
        _uow = uow;
        _disciplineCatalogService = disciplineCatalogService;
        _disciplineContentService = disciplineContentService;
        _logger = logger;
    }

    public async Task<int> CreateDisciplineAsync(CreateDisciplineCommand command, CancellationToken ct = default)
    {
        var request = new DisciplineCreateRequest(
            command.Name,
            DisciplineControlType.From(command.ControlType));

        var discipline = await _disciplineCatalogService.CreateDisciplineAsync(request, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Created discipline {DisciplineId} ({Name})", discipline.Id, command.Name);
        return discipline.Id;
    }

    public async Task UpdateDisciplineAsync(UpdateDisciplineCommand command, CancellationToken ct = default)
    {
        var request = new DisciplineUpdateRequest(
            command.Name,
            DisciplineControlType.From(command.ControlType));

        await _disciplineCatalogService.UpdateDisciplineAsync(command.Id, request, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Updated discipline {DisciplineId}", command.Id);
    }

    public async Task DeleteDisciplineAsync(int disciplineId, CancellationToken ct = default)
    {
        await _disciplineCatalogService.DeleteDisciplineAsync(disciplineId, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Deleted discipline {DisciplineId}", disciplineId);
    }

    public async Task<int> CreateTopicAsync(CreateTopicCommand command, CancellationToken ct = default)
    {
        var request = new TopicCreateRequest(
            command.DisciplineId,
            command.Name,
            command.OrderNumber);

        var topic = await _disciplineContentService.CreateTopicAsync(request, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Created topic {TopicId} ({Name})", topic.Id, command.Name);
        return topic.Id;
    }

    public async Task UpdateTopicAsync(UpdateTopicCommand command, CancellationToken ct = default)
    {
        var request = new TopicUpdateRequest(command.Name);

        var topic = await _disciplineContentService.UpdateTopicAsync(command.Id, request, ct);
        await _uow.SaveChangesAsync(ct);

        // Note: OrderNumber update would require reordering, which is a separate operation
        // For now, we only update the name as per the domain service interface
        _logger.LogInformation("Updated topic {TopicId}", command.Id);
    }

    public async Task DeleteTopicAsync(int topicId, CancellationToken ct = default)
    {
        await _disciplineContentService.DeleteTopicAsync(topicId, cascade: false, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Deleted topic {TopicId}", topicId);
    }

    public async Task<int> CreateClassAsync(CreateClassCommand command, CancellationToken ct = default)
    {
        // Get topic to determine discipline
        var topic = await _disciplineContentService.GetTopicAsync(command.TopicId, ct);
        if (topic == null)
            throw new InvalidOperationException($"Topic with ID {command.TopicId} not found.");

        var request = new ClassSessionCreateRequest(
            topic.DisciplineId,
            command.TopicId,
            command.Name,
            ClassType.From(command.ClassType),
            command.MaxMark);

        var classSession = await _disciplineContentService.CreateClassSessionAsync(request, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Created class {ClassId} ({Name})", classSession.Id, command.Name);
        return classSession.Id;
    }

    public async Task UpdateClassAsync(UpdateClassCommand command, CancellationToken ct = default)
    {
        var request = new ClassSessionUpdateRequest(
            command.Name,
            ClassType.From(command.ClassType),
            command.MaxMark);

        await _disciplineContentService.UpdateClassSessionAsync(command.Id, request, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Updated class {ClassId}", command.Id);
    }

    public async Task DeleteClassAsync(int classId, CancellationToken ct = default)
    {
        await _disciplineContentService.DeleteClassSessionAsync(classId, cascadeResources: false, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Deleted class {ClassId}", classId);
    }

    public async Task<int> AttachClassResourceAsync(AttachClassResourceCommand command, CancellationToken ct = default)
    {
        // Determine discipline ID
        int disciplineId;
        if (command.ClassId.HasValue)
        {
            var classSession = await _disciplineContentService.GetClassSessionAsync(command.ClassId.Value, ct);
            if (classSession == null)
                throw new InvalidOperationException($"Class with ID {command.ClassId.Value} not found.");
            disciplineId = classSession.DisciplineId ?? throw new InvalidOperationException("Class does not have a discipline.");
        }
        else if (command.TopicId.HasValue)
        {
            var topic = await _disciplineContentService.GetTopicAsync(command.TopicId.Value, ct);
            if (topic == null)
                throw new InvalidOperationException($"Topic with ID {command.TopicId.Value} not found.");
            disciplineId = topic.DisciplineId;
        }
        else
        {
            throw new InvalidOperationException("Either ClassId or TopicId must be provided.");
        }

        var request = new ClassResourceCreateRequest(
            disciplineId,
            ResourceType.From(command.ResourceType),
            command.DisplayName,
            command.TopicId,
            command.ClassId,
            command.FilePath,
            command.Url,
            command.FileSize,
            command.ContentType,
            null);

        var resource = await _disciplineContentService.CreateClassResourceAsync(request, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Attached class resource {ResourceId} ({DisplayName})", resource.Id, command.DisplayName);
        return resource.Id;
    }

    public async Task UpdateClassResourceAsync(UpdateClassResourceCommand command, CancellationToken ct = default)
    {
        var resource = await _disciplineContentService.GetClassResourceAsync(command.Id, ct);
        if (resource == null)
            throw new InvalidOperationException($"Class resource with ID {command.Id} not found.");

        var request = new ClassResourceUpdateRequest(
            resource.ResourceType,
            command.DisplayName,
            resource.TopicId,
            resource.ClassId,
            command.FilePath,
            command.Url,
            resource.FileSize,
            resource.ContentType,
            resource.UploadedByTeacherId);

        await _disciplineContentService.UpdateClassResourceAsync(command.Id, request, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Updated class resource {ResourceId}", command.Id);
    }

    public async Task RemoveClassResourceAsync(int classResourceId, CancellationToken ct = default)
    {
        await _disciplineContentService.DeleteClassResourceAsync(classResourceId, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Removed class resource {ResourceId}", classResourceId);
    }

    public async Task<IReadOnlyList<TopicDto>> GetTopicsByDisciplineAsync(int disciplineId, CancellationToken ct = default)
    {
        // Use repository for query operations (read-only)
        var topics = await _uow.Topics.ListAsync(t => t.DisciplineId == disciplineId, ct);
        return topics
            .OrderBy(t => t.OrderNumber)
            .Select(t => new TopicDto
            {
                Id = t.Id,
                Name = t.Name,
                OrderNumber = t.OrderNumber
            })
            .ToList();
    }

    public async Task<TopicDto?> GetTopicByIdAsync(int topicId, CancellationToken ct = default)
    {
        var topic = await _disciplineContentService.GetTopicAsync(topicId, ct);
        if (topic == null) return null;

        return new TopicDto
        {
            Id = topic.Id,
            Name = topic.Name,
            OrderNumber = topic.OrderNumber
        };
    }

    public async Task<IReadOnlyList<ClassDto>> GetClassesByDisciplineAsync(int disciplineId, CancellationToken ct = default)
    {
        // Use repository for query operations (read-only)
        var classes = await _uow.ClassSessions.ListAsync(c => c.DisciplineId == disciplineId, ct);
        return classes
            .Select(c => new ClassDto
            {
                Id = c.Id,
                TopicId = c.TopicId,
                Name = c.Name,
                ClassType = c.ClassType.Value,
                MaxMark = c.MaxMark
            })
            .ToList();
    }

    public async Task<ClassDto?> GetClassByIdAsync(int classId, CancellationToken ct = default)
    {
        var classEntity = await _disciplineContentService.GetClassSessionAsync(classId, ct);
        if (classEntity == null) return null;

        return new ClassDto
        {
            Id = classEntity.Id,
            TopicId = classEntity.TopicId,
            Name = classEntity.Name,
            ClassType = classEntity.ClassType.Value,
            MaxMark = classEntity.MaxMark
        };
    }

    public async Task<IReadOnlyList<ClassResourceDto>> GetResourcesByDisciplineAsync(int disciplineId, CancellationToken ct = default)
    {
        // Get all topics and classes for this discipline
        var topics = await _uow.Topics.ListAsync(t => t.DisciplineId == disciplineId, ct);
        var topicIds = topics.Select(t => t.Id).ToList();
        var classes = await _uow.ClassSessions.ListAsync(c => c.DisciplineId == disciplineId, ct);
        var classIds = classes.Select(c => c.Id).ToList();

        // Get resources attached to these topics or classes
        var allResources = await _uow.ClassResources.ListAsync(ct);
        var resources = allResources
            .Where(r => (r.ClassId.HasValue && classIds.Contains(r.ClassId.Value)) ||
                       (r.TopicId.HasValue && topicIds.Contains(r.TopicId.Value)))
            .Select(r => new ClassResourceDto
            {
                Id = r.Id,
                ClassId = r.ClassId,
                TopicId = r.TopicId,
                ResourceType = r.ResourceType.Value,
                DisplayName = r.DisplayName,
                FilePath = r.FilePath,
                Url = r.Url
            })
            .ToList();

        return resources;
    }

    public async Task<ClassResourceDto?> GetResourceByIdAsync(int resourceId, CancellationToken ct = default)
    {
        var resource = await _disciplineContentService.GetClassResourceAsync(resourceId, ct);
        if (resource == null) return null;

        return new ClassResourceDto
        {
            Id = resource.Id,
            ClassId = resource.ClassId,
            TopicId = resource.TopicId,
            ResourceType = resource.ResourceType.Value,
            DisplayName = resource.DisplayName,
            FilePath = resource.FilePath,
            Url = resource.Url
        };
    }
}
