using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Entities;
using DomainLayer.ValueObjects;

namespace DomainLayer.Interfaces.Services;

public interface IDisciplineContentService
{
    Task<Topic> CreateTopicAsync(TopicCreateRequest request, CancellationToken cancellationToken = default);
    Task<Topic> UpdateTopicAsync(int topicId, TopicUpdateRequest request, CancellationToken cancellationToken = default);
    Task ReorderTopicsAsync(int disciplineId, IReadOnlyCollection<TopicOrderUpdate> ordering, CancellationToken cancellationToken = default);
    Task DeleteTopicAsync(int topicId, bool cascade = false, CancellationToken cancellationToken = default);
    Task<Topic?> GetTopicAsync(int topicId, CancellationToken cancellationToken = default);

    Task<ClassSession> CreateClassSessionAsync(ClassSessionCreateRequest request, CancellationToken cancellationToken = default);
    Task<ClassSession> UpdateClassSessionAsync(int classSessionId, ClassSessionUpdateRequest request, CancellationToken cancellationToken = default);
    Task DeleteClassSessionAsync(int classSessionId, bool cascadeResources = false, CancellationToken cancellationToken = default);
    Task<ClassSession?> GetClassSessionAsync(int classSessionId, CancellationToken cancellationToken = default);

    Task<ClassResource> CreateClassResourceAsync(ClassResourceCreateRequest request, CancellationToken cancellationToken = default);
    Task<ClassResource> UpdateClassResourceAsync(int resourceId, ClassResourceUpdateRequest request, CancellationToken cancellationToken = default);
    Task DeleteClassResourceAsync(int resourceId, CancellationToken cancellationToken = default);
    Task<ClassResource?> GetClassResourceAsync(int resourceId, CancellationToken cancellationToken = default);
}


