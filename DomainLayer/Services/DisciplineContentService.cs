using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Entities;
using DomainLayer.Events;
using DomainLayer.Exceptions;
using DomainLayer.Interfaces.Repositories;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;

namespace DomainLayer.Services;

public class DisciplineContentService : IDisciplineContentService
{
    private readonly IDisciplineRepository _disciplineRepository;
    private readonly ITopicRepository _topicRepository;
    private readonly IClassSessionRepository _classSessionRepository;
    private readonly IClassResourceRepository _classResourceRepository;
    private readonly ITeacherRepository _teacherRepository;
    private readonly IStudentClassMarkRepository _studentClassMarkRepository;
    private readonly IDomainEventDispatcher _eventDispatcher;

    public DisciplineContentService(
        IDisciplineRepository disciplineRepository,
        ITopicRepository topicRepository,
        IClassSessionRepository classSessionRepository,
        IClassResourceRepository classResourceRepository,
        ITeacherRepository teacherRepository,
        IStudentClassMarkRepository studentClassMarkRepository,
        IDomainEventDispatcher eventDispatcher)
    {
        _disciplineRepository = disciplineRepository;
        _topicRepository = topicRepository;
        _classSessionRepository = classSessionRepository;
        _classResourceRepository = classResourceRepository;
        _teacherRepository = teacherRepository;
        _studentClassMarkRepository = studentClassMarkRepository;
        _eventDispatcher = eventDispatcher;
    }

    public async Task<Topic> CreateTopicAsync(TopicCreateRequest request, CancellationToken cancellationToken = default)
    {
        var discipline = await EnsureDisciplineExistsAsync(request.DisciplineId, cancellationToken);
        var normalizedName = NormalizeAndValidateTopicName(request.Name);

        var existingTopics = _topicRepository.Query(t => t.DisciplineId == discipline.Id)
            .OrderBy(t => t.OrderNumber)
            .ToList();

        var targetOrder = ResolveOrderNumber(request.DesiredOrderNumber, existingTopics.Count);
        EnsureOrderCapacity(existingTopics.Count);

        if (targetOrder <= existingTopics.Count)
        {
            await ShiftTopicOrdersAsync(existingTopics.Where(t => t.OrderNumber >= targetOrder).ToList(), 1, cancellationToken);
        }

        var topic = new Topic
        {
            DisciplineId = discipline.Id,
            Name = normalizedName,
            OrderNumber = targetOrder
        };

        await _topicRepository.AddAsync(topic, cancellationToken);
        await _eventDispatcher.DispatchAsync(new TopicCreatedEvent(topic, DateTime.UtcNow), cancellationToken);

        return topic;
    }

    public async Task<Topic> UpdateTopicAsync(int topicId, TopicUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var topic = await _topicRepository.GetByIdAsync(topicId, cancellationToken)
                    ?? throw new NotFoundException($"Topic {topicId} was not found.");

        var normalizedName = NormalizeAndValidateTopicName(request.Name);

        if (!string.Equals(topic.Name, normalizedName, StringComparison.Ordinal))
        {
            topic.Name = normalizedName;
            await _topicRepository.UpdateAsync(topic, cancellationToken);
            await _eventDispatcher.DispatchAsync(new TopicUpdatedEvent(topic, DateTime.UtcNow), cancellationToken);
        }

        return topic;
    }

    public async Task ReorderTopicsAsync(int disciplineId, IReadOnlyCollection<TopicOrderUpdate> ordering, CancellationToken cancellationToken = default)
    {
        if (ordering is null)
        {
            throw new ArgumentNullException(nameof(ordering));
        }

        await EnsureDisciplineExistsAsync(disciplineId, cancellationToken);

        var topics = _topicRepository.Query(t => t.DisciplineId == disciplineId)
            .OrderBy(t => t.OrderNumber)
            .ToList();

        if (topics.Count == 0)
        {
            return;
        }

        if (ordering.Count != topics.Count)
        {
            throw new DomainException("Ordering must include all topics within the discipline.");
        }

        var orderMap = ordering.ToDictionary(x => x.TopicId, x => x.OrderNumber);

        ValidateOrderSequence(orderMap.Values, topics.Count);

        var dirtyTopics = new List<Topic>();

        foreach (var topic in topics)
        {
            if (!orderMap.TryGetValue(topic.Id, out var newOrder))
            {
                throw new DomainException($"Ordering information missing for topic {topic.Id}.");
            }

            if (topic.OrderNumber != newOrder)
            {
                topic.OrderNumber = newOrder;
                dirtyTopics.Add(topic);
            }
        }

        if (dirtyTopics.Count == 0)
        {
            return;
        }

        foreach (var topic in dirtyTopics)
        {
            await _topicRepository.UpdateAsync(topic, cancellationToken);
            await _eventDispatcher.DispatchAsync(new TopicUpdatedEvent(topic, DateTime.UtcNow), cancellationToken);
        }
    }

    public async Task DeleteTopicAsync(int topicId, bool cascade = false, CancellationToken cancellationToken = default)
    {
        var topic = await _topicRepository.GetByIdAsync(topicId, cancellationToken)
                    ?? throw new NotFoundException($"Topic {topicId} was not found.");

        var classes = _classSessionRepository.Query(cls => cls.TopicId == topic.Id).ToList();
        var directResources = _classResourceRepository.Query(res => res.TopicId == topic.Id).ToList();

        if (!cascade)
        {
            if (classes.Count > 0)
            {
                throw new DomainException("Cannot delete topic with existing classes. Remove or cascade delete classes first.");
            }

            if (directResources.Count > 0)
            {
                throw new DomainException("Cannot delete topic with existing resources. Remove or cascade delete resources first.");
            }
        }
        else
        {
            foreach (var @class in classes)
            {
                await DeleteClassSessionInternalAsync(@class, cascadeResources: true, cancellationToken, raiseEvent: true);
            }

            foreach (var resource in directResources)
            {
                await DeleteResourceInternalAsync(resource, cancellationToken);
            }
        }

        await _topicRepository.RemoveAsync(topic, cancellationToken);
        await _eventDispatcher.DispatchAsync(new TopicDeletedEvent(topic.Id, topic.DisciplineId, DateTime.UtcNow), cancellationToken);

        await CloseTopicOrderGapsAsync(topic.DisciplineId, topic.OrderNumber, cancellationToken);
    }

    public Task<Topic?> GetTopicAsync(int topicId, CancellationToken cancellationToken = default) =>
        _topicRepository.GetByIdAsync(topicId, cancellationToken);

    public async Task<ClassSession> CreateClassSessionAsync(ClassSessionCreateRequest request, CancellationToken cancellationToken = default)
    {
        var discipline = await EnsureDisciplineExistsAsync(request.DisciplineId, cancellationToken);
        var topic = await EnsureTopicExistsAsync(request.TopicId, cancellationToken);

        if (topic.DisciplineId != discipline.Id)
        {
            throw new DomainException("Topic does not belong to the specified discipline.");
        }

        var normalizedName = NormalizeAndValidateClassName(request.Name);
        ValidateClassType(request.ClassType);
        ValidateMaxMark(request.MaxMark);
        EnsureClassNameIsUnique(topic.Id, normalizedName, request.ClassType, null);

        var classSession = new ClassSession
        {
            TopicId = topic.Id,
            DisciplineId = discipline.Id,
            Name = normalizedName,
            ClassType = request.ClassType,
            MaxMark = request.MaxMark
        };

        await _classSessionRepository.AddAsync(classSession, cancellationToken);
        await _eventDispatcher.DispatchAsync(new ClassSessionScheduledEvent(classSession, DateTime.UtcNow), cancellationToken);

        return classSession;
    }

    public async Task<ClassSession> UpdateClassSessionAsync(int classSessionId, ClassSessionUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var classSession = await _classSessionRepository.GetByIdAsync(classSessionId, cancellationToken)
                           ?? throw new NotFoundException($"Class session {classSessionId} was not found.");

        var normalizedName = NormalizeAndValidateClassName(request.Name);
        ValidateClassType(request.ClassType);
        ValidateMaxMark(request.MaxMark);
        EnsureClassNameIsUnique(classSession.TopicId, normalizedName, request.ClassType, classSessionId);

        var hasChanges = false;

        if (!string.Equals(classSession.Name, normalizedName, StringComparison.Ordinal))
        {
            classSession.Name = normalizedName;
            hasChanges = true;
        }

        if (!string.Equals(classSession.ClassType.Value, request.ClassType.Value, StringComparison.Ordinal))
        {
            classSession.ClassType = request.ClassType;
            hasChanges = true;
        }

        if (classSession.MaxMark != request.MaxMark)
        {
            classSession.MaxMark = request.MaxMark;
            hasChanges = true;
        }

        if (hasChanges)
        {
            await _classSessionRepository.UpdateAsync(classSession, cancellationToken);
            await _eventDispatcher.DispatchAsync(new ClassSessionUpdatedEvent(classSession, DateTime.UtcNow), cancellationToken);
        }

        return classSession;
    }

    public async Task DeleteClassSessionAsync(int classSessionId, bool cascadeResources = false, CancellationToken cancellationToken = default)
    {
        var classSession = await _classSessionRepository.GetByIdAsync(classSessionId, cancellationToken)
                           ?? throw new NotFoundException($"Class session {classSessionId} was not found.");

        await DeleteClassSessionInternalAsync(classSession, cascadeResources, cancellationToken, raiseEvent: true);
    }

    public Task<ClassSession?> GetClassSessionAsync(int classSessionId, CancellationToken cancellationToken = default) =>
        _classSessionRepository.GetByIdAsync(classSessionId, cancellationToken);

    public async Task<ClassResource> CreateClassResourceAsync(ClassResourceCreateRequest request, CancellationToken cancellationToken = default)
    {
        var discipline = await EnsureDisciplineExistsAsync(request.DisciplineId, cancellationToken);
        var normalizedDisplayName = NormalizeAndValidateResourceDisplayName(request.DisplayName);

        ClassSession? classSession = null;
        Topic? topic = null;

        if (request.ClassId.HasValue)
        {
            classSession = await EnsureClassSessionExistsAsync(request.ClassId.Value, cancellationToken);

            if (classSession.DisciplineId != discipline.Id)
            {
                throw new DomainException("Class session does not belong to the specified discipline.");
            }
        }

        if (request.TopicId.HasValue)
        {
            topic = await EnsureTopicExistsAsync(request.TopicId.Value, cancellationToken);

            if (topic.DisciplineId != discipline.Id)
            {
                throw new DomainException("Topic does not belong to the specified discipline.");
            }

            if (classSession != null && classSession.TopicId != topic.Id)
            {
                throw new DomainException("Class session and topic do not match.");
            }
        }

        ValidateResourcePayload(request.ResourceType, request.FilePath, request.Url, request.FileSize);
        await EnsureTeacherExistsIfProvidedAsync(request.UploadedByTeacherId, cancellationToken);

        if (classSession is null && topic is null)
        {
            throw new DomainException("Resource must be associated with a topic or a class.");
        }

        var resource = new ClassResource
        {
            ClassId = classSession?.Id,
            TopicId = topic?.Id,
            ResourceType = request.ResourceType,
            DisplayName = normalizedDisplayName,
            FilePath = NormalizeOptional(request.FilePath),
            Url = NormalizeOptional(request.Url),
            FileSize = request.FileSize,
            ContentType = NormalizeOptional(request.ContentType),
            UploadedAt = DateTime.UtcNow,
            UploadedByTeacherId = request.UploadedByTeacherId
        };

        await _classResourceRepository.AddAsync(resource, cancellationToken);
        await _eventDispatcher.DispatchAsync(new ClassResourceAttachedEvent(resource, DateTime.UtcNow), cancellationToken);

        return resource;
    }

    public async Task<ClassResource> UpdateClassResourceAsync(int resourceId, ClassResourceUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var resource = await _classResourceRepository.GetByIdAsync(resourceId, cancellationToken)
                       ?? throw new NotFoundException($"Class resource {resourceId} was not found.");

        var disciplineId = DetermineDisciplineIdForResource(resource);
        await EnsureDisciplineExistsAsync(disciplineId, cancellationToken);
        var normalizedDisplayName = NormalizeAndValidateResourceDisplayName(request.DisplayName);

        ClassSession? classSession = null;
        Topic? topic = null;

        var targetClassId = request.ClassId ?? resource.ClassId;
        var targetTopicId = request.TopicId ?? resource.TopicId;

        if (!targetClassId.HasValue && !targetTopicId.HasValue)
        {
            throw new DomainException("Resource must be associated with a topic or a class.");
        }

        if (targetClassId.HasValue)
        {
            classSession = await EnsureClassSessionExistsAsync(targetClassId.Value, cancellationToken);

            var classDisciplineId = DetermineDisciplineIdForClassSession(classSession);

            if (classDisciplineId != disciplineId)
            {
                throw new DomainException("Class session does not belong to the resource's discipline.");
            }
        }

        if (targetTopicId.HasValue)
        {
            topic = await EnsureTopicExistsAsync(targetTopicId.Value, cancellationToken);

            if (topic.DisciplineId != disciplineId)
            {
                throw new DomainException("Topic does not belong to the resource's discipline.");
            }

            if (classSession != null && classSession.TopicId != topic.Id)
            {
                throw new DomainException("Class session and topic do not match.");
            }
        }

        ValidateResourcePayload(request.ResourceType, request.FilePath, request.Url, request.FileSize);
        await EnsureTeacherExistsIfProvidedAsync(request.UploadedByTeacherId, cancellationToken);

        var hasChanges = false;

        if (!string.Equals(resource.DisplayName, normalizedDisplayName, StringComparison.Ordinal))
        {
            resource.DisplayName = normalizedDisplayName;
            hasChanges = true;
        }

        if (!string.Equals(resource.ResourceType.Value, request.ResourceType.Value, StringComparison.Ordinal))
        {
            resource.ResourceType = request.ResourceType;
            hasChanges = true;
        }

        var normalizedFilePath = NormalizeOptional(request.FilePath);
        if (!string.Equals(resource.FilePath, normalizedFilePath, StringComparison.Ordinal))
        {
            resource.FilePath = normalizedFilePath;
            hasChanges = true;
        }

        var normalizedUrl = NormalizeOptional(request.Url);
        if (!string.Equals(resource.Url, normalizedUrl, StringComparison.Ordinal))
        {
            resource.Url = normalizedUrl;
            hasChanges = true;
        }

        if (resource.FileSize != request.FileSize)
        {
            resource.FileSize = request.FileSize;
            hasChanges = true;
        }

        var normalizedContentType = NormalizeOptional(request.ContentType);
        if (!string.Equals(resource.ContentType, normalizedContentType, StringComparison.Ordinal))
        {
            resource.ContentType = normalizedContentType;
            hasChanges = true;
        }

        var newTopicId = topic?.Id ?? (request.TopicId.HasValue ? request.TopicId : resource.TopicId);
        if (resource.TopicId != newTopicId)
        {
            resource.TopicId = newTopicId;
            hasChanges = true;
        }

        var newClassId = classSession?.Id ?? (request.ClassId.HasValue ? request.ClassId : resource.ClassId);
        if (resource.ClassId != newClassId)
        {
            resource.ClassId = newClassId;
            hasChanges = true;
        }

        if (resource.UploadedByTeacherId != request.UploadedByTeacherId)
        {
            resource.UploadedByTeacherId = request.UploadedByTeacherId;
            hasChanges = true;
        }

        if (hasChanges)
        {
            await _classResourceRepository.UpdateAsync(resource, cancellationToken);
            await _eventDispatcher.DispatchAsync(new ClassResourceUpdatedEvent(resource, DateTime.UtcNow), cancellationToken);
        }

        return resource;
    }

    public async Task DeleteClassResourceAsync(int resourceId, CancellationToken cancellationToken = default)
    {
        var resource = await _classResourceRepository.GetByIdAsync(resourceId, cancellationToken)
                       ?? throw new NotFoundException($"Class resource {resourceId} was not found.");

        await DeleteResourceInternalAsync(resource, cancellationToken);
    }

    public Task<ClassResource?> GetClassResourceAsync(int resourceId, CancellationToken cancellationToken = default) =>
        _classResourceRepository.GetByIdAsync(resourceId, cancellationToken);

    private async Task DeleteClassSessionInternalAsync(ClassSession classSession, bool cascadeResources, CancellationToken cancellationToken, bool raiseEvent)
    {
        if (_studentClassMarkRepository.Query(mark => mark.ClassId == classSession.Id).Any())
        {
            throw new DomainException("Cannot delete class session while student marks exist for it.");
        }

        var resources = _classResourceRepository.Query(res => res.ClassId == classSession.Id).ToList();

        if (resources.Count > 0 && !cascadeResources)
        {
            throw new DomainException("Cannot delete class session with attached resources. Remove resources first or enable cascading.");
        }

        foreach (var resource in resources)
        {
            await DeleteResourceInternalAsync(resource, cancellationToken);
        }

        await _classSessionRepository.RemoveAsync(classSession, cancellationToken);

        if (raiseEvent)
        {
            var disciplineId = DetermineDisciplineIdForClassSession(classSession);
            await _eventDispatcher.DispatchAsync(
                new ClassSessionCancelledEvent(classSession.Id, classSession.TopicId, disciplineId, DateTime.UtcNow),
                cancellationToken);
        }
    }

    private async Task DeleteResourceInternalAsync(ClassResource resource, CancellationToken cancellationToken)
    {
        var disciplineId = DetermineDisciplineIdForResource(resource);

        await _classResourceRepository.RemoveAsync(resource, cancellationToken);
        await _eventDispatcher.DispatchAsync(
            new ClassResourceRemovedEvent(resource.Id, resource.ClassId, resource.TopicId, disciplineId, DateTime.UtcNow),
            cancellationToken);
    }

    private static byte ResolveOrderNumber(byte? requestedOrder, int existingCount)
    {
        if (requestedOrder.HasValue)
        {
            if (requestedOrder.Value < 1 || requestedOrder.Value > existingCount + 1)
            {
                throw new DomainException("Requested order number is out of range.");
            }

            return requestedOrder.Value;
        }

        var nextOrder = existingCount + 1;

        if (nextOrder > byte.MaxValue)
        {
            throw new DomainException("Maximum number of items reached for ordering.");
        }

        return (byte)nextOrder;
    }

    private static void ValidateOrderSequence(IEnumerable<byte> orderValues, int expectedCount)
    {
        var ordered = orderValues.OrderBy(x => x).ToArray();

        for (var index = 0; index < expectedCount; index++)
        {
            var expected = (byte)(index + 1);
            if (ordered[index] != expected)
            {
                throw new DomainException("Ordering must be a contiguous sequence starting from 1.");
            }
        }
    }

    private static void EnsureOrderCapacity(int existingCount)
    {
        if (existingCount >= byte.MaxValue)
        {
            throw new DomainException("Maximum number of items reached for ordering.");
        }
    }

    private static string NormalizeAndValidateTopicName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Topic name is required.");
        }

        var trimmed = name.Trim();

        if (trimmed.Length > 50)
        {
            throw new DomainException("Topic name must not exceed 50 characters.");
        }

        return trimmed;
    }

    private static string NormalizeAndValidateClassName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Class name is required.");
        }

        var trimmed = name.Trim();

        if (trimmed.Length > 50)
        {
            throw new DomainException("Class name must not exceed 50 characters.");
        }

        return trimmed;
    }

    private static string NormalizeAndValidateResourceDisplayName(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new DomainException("Resource display name is required.");
        }

        var trimmed = displayName.Trim();

        if (trimmed.Length > 200)
        {
            throw new DomainException("Resource display name must not exceed 200 characters.");
        }

        return trimmed;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void ValidateClassType(ClassType classType) =>
        _ = classType.Value;

    private static void ValidateMaxMark(byte maxMark)
    {
        if (maxMark is < 1 or > 100)
        {
            throw new DomainException("Class maximum mark must be between 1 and 100.");
        }
    }

    private static void ValidateResourcePayload(ResourceType resourceType, string? filePath, string? url, long? fileSize)
    {
        _ = resourceType.Value;

        switch (resourceType.Value)
        {
            case "File":
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    throw new DomainException("File resources must specify a file path.");
                }

                if (!fileSize.HasValue || fileSize.Value <= 0)
                {
                    throw new DomainException("File resources must specify a positive file size.");
                }

                break;
            case "Link":
                if (string.IsNullOrWhiteSpace(url))
                {
                    throw new DomainException("Link resources must specify a URL.");
                }

                break;
            default:
                throw new DomainException($"Unsupported resource type '{resourceType.Value}'.");
        }
    }

    private void EnsureClassNameIsUnique(int topicId, string name, ClassType classType, int? excludingClassId)
    {
        // Load all classes for the topic first, then filter in memory
        // This avoids EF Core translation issues with ToLower() and Value property
        var allClasses = _classSessionRepository.Query(cls => cls.TopicId == topicId).ToList();
        
        var loweredName = name.ToLowerInvariant();
        var matchingClass = allClasses.FirstOrDefault(cls =>
            cls.Name.ToLowerInvariant() == loweredName &&
            cls.ClassType.Value == classType.Value &&
            (!excludingClassId.HasValue || cls.Id != excludingClassId.Value));

        if (matchingClass != null)
        {
            throw new DomainException($"Class '{name}' with type '{classType.Value}' already exists for the topic.");
        }
    }

    private async Task ShiftTopicOrdersAsync(IReadOnlyCollection<Topic> topics, int delta, CancellationToken cancellationToken)
    {
        foreach (var topic in topics.OrderByDescending(t => t.OrderNumber))
        {
            topic.OrderNumber = (byte)(topic.OrderNumber + delta);
            await _topicRepository.UpdateAsync(topic, cancellationToken);
        }
    }

    private async Task CloseTopicOrderGapsAsync(int disciplineId, byte removedOrder, CancellationToken cancellationToken)
    {
        var affectedTopics = _topicRepository.Query(t => t.DisciplineId == disciplineId && t.OrderNumber > removedOrder)
            .ToList();

        foreach (var topic in affectedTopics)
        {
            topic.OrderNumber--;
            await _topicRepository.UpdateAsync(topic, cancellationToken);
        }
    }

    private async Task<Discipline> EnsureDisciplineExistsAsync(int disciplineId, CancellationToken cancellationToken)
    {
        var discipline = await _disciplineRepository.GetByIdAsync(disciplineId, cancellationToken)
                         ?? throw new NotFoundException($"Discipline {disciplineId} was not found.");
        return discipline;
    }

    private async Task<Topic> EnsureTopicExistsAsync(int topicId, CancellationToken cancellationToken)
    {
        var topic = await _topicRepository.GetByIdAsync(topicId, cancellationToken)
                    ?? throw new NotFoundException($"Topic {topicId} was not found.");
        return topic;
    }

    private async Task<ClassSession> EnsureClassSessionExistsAsync(int classSessionId, CancellationToken cancellationToken)
    {
        var classSession = await _classSessionRepository.GetByIdAsync(classSessionId, cancellationToken)
                           ?? throw new NotFoundException($"Class session {classSessionId} was not found.");
        return classSession;
    }

    private async Task EnsureTeacherExistsIfProvidedAsync(int? teacherId, CancellationToken cancellationToken)
    {
        if (!teacherId.HasValue)
        {
            return;
        }

        var teacherExists = _teacherRepository.Query(t => t.Id == teacherId.Value).Any();

        if (!teacherExists)
        {
            throw new DomainException($"Teacher {teacherId.Value} was not found.");
        }
    }

    private int DetermineDisciplineIdForResource(ClassResource resource)
    {
        if (resource.ClassId.HasValue)
        {
            var classSnapshot = _classSessionRepository.Query(cls => cls.Id == resource.ClassId.Value)
                .Select(cls => new { cls.DisciplineId, cls.TopicId })
                .FirstOrDefault();

            if (classSnapshot is not null)
            {
                if (classSnapshot.DisciplineId.HasValue)
                {
                    return classSnapshot.DisciplineId.Value;
                }

                var topicDiscipline = _topicRepository.Query(topic => topic.Id == classSnapshot.TopicId)
                    .Select(topic => topic.DisciplineId)
                    .FirstOrDefault();

                if (topicDiscipline != 0)
                {
                    return topicDiscipline;
                }
            }
        }

        if (resource.TopicId.HasValue)
        {
            var topicEntry = _topicRepository.Query(topic => topic.Id == resource.TopicId.Value)
                .Select(topic => topic.DisciplineId)
                .FirstOrDefault();

            if (topicEntry != 0)
            {
                return topicEntry;
            }
        }

        throw new DomainException("Unable to determine discipline for the resource.");
    }

    private int DetermineDisciplineIdForClassSession(ClassSession classSession)
    {
        if (classSession.DisciplineId.HasValue)
        {
            return classSession.DisciplineId.Value;
        }

        var topicDiscipline = _topicRepository.Query(topic => topic.Id == classSession.TopicId)
            .Select(topic => topic.DisciplineId)
            .FirstOrDefault();

        if (topicDiscipline == 0)
        {
            throw new DomainException("Unable to determine discipline for the class session.");
        }

        return topicDiscipline;
    }
}


