using ApplicationLayer.DTOs.Admin;
using ApplicationLayer.Interfaces.Admin;
using DomainLayer.Entities;
using DomainLayer.Events;
using DomainLayer.Interfaces;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace ApplicationLayer.Services.Admin;

public sealed class AdminCatalogService : IAdminCatalogService
{
    private readonly IUnitOfWork _uow;
    private readonly IDomainEventDispatcher _eventDispatcher;
    private readonly ILogger<AdminCatalogService> _logger;

    public AdminCatalogService(
        IUnitOfWork uow,
        IDomainEventDispatcher eventDispatcher,
        ILogger<AdminCatalogService> logger)
    {
        _uow = uow;
        _eventDispatcher = eventDispatcher;
        _logger = logger;
    }

    public async Task<int> CreateDisciplineAsync(CreateDisciplineCommand command, CancellationToken ct = default)
    {
        var discipline = new Discipline
        {
            Name = command.Name,
            ControlTypeId = command.ControlType
        };

        await _uow.Disciplines.AddAsync(discipline, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new DisciplineCreatedEvent(discipline, DateTime.UtcNow), ct);

        _logger.LogInformation("Created discipline {DisciplineId} ({Name})", discipline.Id, command.Name);
        return discipline.Id;
    }

    public async Task UpdateDisciplineAsync(UpdateDisciplineCommand command, CancellationToken ct = default)
    {
        var discipline = await _uow.Disciplines.GetByIdAsync(command.Id, ct);
        if (discipline == null)
            throw new InvalidOperationException($"Discipline with ID {command.Id} not found.");

        discipline.Name = command.Name;
        discipline.ControlTypeId = command.ControlType;

        await _uow.Disciplines.UpdateAsync(discipline, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new DisciplineUpdatedEvent(discipline, DateTime.UtcNow), ct);

        _logger.LogInformation("Updated discipline {DisciplineId}", command.Id);
    }

    public async Task DeleteDisciplineAsync(int disciplineId, CancellationToken ct = default)
    {
        var discipline = await _uow.Disciplines.GetByIdAsync(disciplineId, ct);
        if (discipline == null)
            throw new InvalidOperationException($"Discipline with ID {disciplineId} not found.");

        await _uow.Disciplines.RemoveAsync(discipline, ct);
        await _uow.SaveChangesAsync(ct);

        var disciplineName = discipline.Name;
        await _eventDispatcher.DispatchAsync(
            new DisciplineDeletedEvent(disciplineId, disciplineName, DateTime.UtcNow), ct);

        _logger.LogInformation("Deleted discipline {DisciplineId}", disciplineId);
    }

    public async Task<int> CreateTopicAsync(CreateTopicCommand command, CancellationToken ct = default)
    {
        var discipline = await _uow.Disciplines.GetByIdAsync(command.DisciplineId, ct);
        if (discipline == null)
            throw new InvalidOperationException($"Discipline with ID {command.DisciplineId} not found.");

        var topic = new Topic
        {
            DisciplineId = command.DisciplineId,
            Name = command.Name,
            OrderNumber = command.OrderNumber
        };

        await _uow.Topics.AddAsync(topic, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new TopicCreatedEvent(topic, DateTime.UtcNow), ct);

        _logger.LogInformation("Created topic {TopicId} ({Name})", topic.Id, command.Name);
        return topic.Id;
    }

    public async Task UpdateTopicAsync(UpdateTopicCommand command, CancellationToken ct = default)
    {
        var topic = await _uow.Topics.GetByIdAsync(command.Id, ct);
        if (topic == null)
            throw new InvalidOperationException($"Topic with ID {command.Id} not found.");

        topic.Name = command.Name;
        topic.OrderNumber = command.OrderNumber;

        await _uow.Topics.UpdateAsync(topic, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new TopicUpdatedEvent(topic, DateTime.UtcNow), ct);

        _logger.LogInformation("Updated topic {TopicId}", command.Id);
    }

    public async Task DeleteTopicAsync(int topicId, CancellationToken ct = default)
    {
        var topic = await _uow.Topics.GetByIdAsync(topicId, ct);
        if (topic == null)
            throw new InvalidOperationException($"Topic with ID {topicId} not found.");

        var disciplineId = topic.DisciplineId;
        await _uow.Topics.RemoveAsync(topic, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new TopicDeletedEvent(topicId, disciplineId, DateTime.UtcNow), ct);

        _logger.LogInformation("Deleted topic {TopicId}", topicId);
    }

    public async Task<int> CreateClassAsync(CreateClassCommand command, CancellationToken ct = default)
    {
        var topic = await _uow.Topics.GetByIdAsync(command.TopicId, ct);
        if (topic == null)
            throw new InvalidOperationException($"Topic with ID {command.TopicId} not found.");

        var classType = ClassType.From(command.ClassType);
        var classSession = new ClassSession
        {
            TopicId = command.TopicId,
            Name = command.Name,
            ClassType = classType,
            MaxMark = command.MaxMark,
            DisciplineId = topic.DisciplineId
        };

        await _uow.ClassSessions.AddAsync(classSession, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new ClassSessionScheduledEvent(classSession, DateTime.UtcNow), ct);

        _logger.LogInformation("Created class {ClassId} ({Name})", classSession.Id, command.Name);
        return classSession.Id;
    }

    public async Task UpdateClassAsync(UpdateClassCommand command, CancellationToken ct = default)
    {
        var classSession = await _uow.ClassSessions.GetByIdAsync(command.Id, ct);
        if (classSession == null)
            throw new InvalidOperationException($"Class with ID {command.Id} not found.");

        classSession.Name = command.Name;
        classSession.ClassType = ClassType.From(command.ClassType);
        classSession.MaxMark = command.MaxMark;

        await _uow.ClassSessions.UpdateAsync(classSession, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new ClassSessionUpdatedEvent(classSession, DateTime.UtcNow), ct);

        _logger.LogInformation("Updated class {ClassId}", command.Id);
    }

    public async Task DeleteClassAsync(int classId, CancellationToken ct = default)
    {
        var classSession = await _uow.ClassSessions.GetByIdAsync(classId, ct);
        if (classSession == null)
            throw new InvalidOperationException($"Class with ID {classId} not found.");

        var topicId = classSession.TopicId;
        var disciplineId = classSession.DisciplineId ?? 0;
        await _uow.ClassSessions.RemoveAsync(classSession, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new ClassSessionCancelledEvent(classId, topicId, disciplineId, DateTime.UtcNow), ct);

        _logger.LogInformation("Deleted class {ClassId}", classId);
    }

    public async Task<int> AttachClassResourceAsync(AttachClassResourceCommand command, CancellationToken ct = default)
    {
        if (command.ClassId.HasValue)
        {
            var classSession = await _uow.ClassSessions.GetByIdAsync(command.ClassId.Value, ct);
            if (classSession == null)
                throw new InvalidOperationException($"Class with ID {command.ClassId.Value} not found.");
        }

        if (command.TopicId.HasValue)
        {
            var topic = await _uow.Topics.GetByIdAsync(command.TopicId.Value, ct);
            if (topic == null)
                throw new InvalidOperationException($"Topic with ID {command.TopicId.Value} not found.");
        }

        var resourceType = ResourceType.From(command.ResourceType);
        var resource = new ClassResource
        {
            ClassId = command.ClassId,
            TopicId = command.TopicId,
            ResourceType = resourceType,
            DisplayName = command.DisplayName,
            FilePath = command.FilePath,
            Url = command.Url,
            FileSize = command.FileSize,
            ContentType = command.ContentType,
            UploadedAt = DateTime.UtcNow
        };

        await _uow.ClassResources.AddAsync(resource, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new ClassResourceAttachedEvent(resource, DateTime.UtcNow), ct);

        _logger.LogInformation("Attached class resource {ResourceId} ({DisplayName})", resource.Id, command.DisplayName);
        return resource.Id;
    }

    public async Task UpdateClassResourceAsync(UpdateClassResourceCommand command, CancellationToken ct = default)
    {
        var resource = await _uow.ClassResources.GetByIdAsync(command.Id, ct);
        if (resource == null)
            throw new InvalidOperationException($"Class resource with ID {command.Id} not found.");

        resource.DisplayName = command.DisplayName;
        resource.FilePath = command.FilePath;
        resource.Url = command.Url;

        await _uow.ClassResources.UpdateAsync(resource, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new ClassResourceUpdatedEvent(resource, DateTime.UtcNow), ct);

        _logger.LogInformation("Updated class resource {ResourceId}", command.Id);
    }

    public async Task RemoveClassResourceAsync(int classResourceId, CancellationToken ct = default)
    {
        var resource = await _uow.ClassResources.GetByIdAsync(classResourceId, ct);
        if (resource == null)
            throw new InvalidOperationException($"Class resource with ID {classResourceId} not found.");

        var classId = resource.ClassId;
        var topicId = resource.TopicId;
        var disciplineId = resource.Class?.DisciplineId ?? resource.Topic?.DisciplineId ?? 0;
        await _uow.ClassResources.RemoveAsync(resource, ct);
        await _uow.SaveChangesAsync(ct);

        await _eventDispatcher.DispatchAsync(
            new ClassResourceRemovedEvent(classResourceId, classId, topicId, disciplineId, DateTime.UtcNow), ct);

        _logger.LogInformation("Removed class resource {ResourceId}", classResourceId);
    }

    public async Task<IReadOnlyList<TopicDto>> GetTopicsByDisciplineAsync(int disciplineId, CancellationToken ct = default)
    {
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
        var topic = await _uow.Topics.GetByIdAsync(topicId, ct);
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
        var classEntity = await _uow.ClassSessions.GetByIdAsync(classId, ct);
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
        var resource = await _uow.ClassResources.GetByIdAsync(resourceId, ct);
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

