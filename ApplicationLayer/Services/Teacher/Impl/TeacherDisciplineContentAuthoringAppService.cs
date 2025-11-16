using ApplicationLayer.DTOs.Public.Teacher;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using DomainLayer.Interfaces;
using InfrastructureLayer.Services.Interfaces;

namespace ApplicationLayer.Services.Teacher.Impl;

public sealed class TeacherDisciplineContentAuthoringAppService : ITeacherDisciplineContentAuthoringAppService
{
	private readonly IDisciplineContentService _contentService;
	private readonly IAuthorizationService _authorizationService;
	private readonly IHttpContextAccessor _httpContextAccessor;
	private readonly IUnitOfWork _unitOfWork;
	private readonly IFileStorageService _fileStorage;

	public TeacherDisciplineContentAuthoringAppService(IDisciplineContentService contentService, IAuthorizationService authorizationService, IHttpContextAccessor httpContextAccessor, IUnitOfWork unitOfWork, IFileStorageService fileStorage)
	{
		_contentService = contentService;
		_authorizationService = authorizationService;
		_httpContextAccessor = httpContextAccessor;
		_unitOfWork = unitOfWork;
		_fileStorage = fileStorage;
	}

	public async Task<int> CreateTopicAsync(int teacherId, int disciplineId, CreateTopicCommand cmd, CancellationToken ct)
	{
		await AuthorizeDisciplineAsync(disciplineId);
		var request = new TopicCreateRequest(disciplineId, cmd.Name, cmd.Order <= 0 ? null : (byte?)cmd.Order);
		var topic = await _contentService.CreateTopicAsync(request, ct);
		await _unitOfWork.SaveChangesAsync(ct);
		return topic.Id;
	}

	public async Task UpdateTopicAsync(int teacherId, int disciplineId, int topicId, UpdateTopicCommand cmd, CancellationToken ct)
	{
		await AuthorizeDisciplineAsync(disciplineId);
		var request = new TopicUpdateRequest(cmd.Name);
		_ = await _contentService.UpdateTopicAsync(topicId, request, ct);
		await _unitOfWork.SaveChangesAsync(ct);
	}

	public async Task DeleteTopicAsync(int teacherId, int disciplineId, int topicId, CancellationToken ct)
	{
		await AuthorizeDisciplineAsync(disciplineId);
		await _contentService.DeleteTopicAsync(topicId, cascade: false, ct);
		await _unitOfWork.SaveChangesAsync(ct);
	}

	public async Task<int> CreateClassAsync(int teacherId, int disciplineId, int topicId, CreateClassCommand cmd, CancellationToken ct)
	{
		await AuthorizeDisciplineAsync(disciplineId);
		var request = new ClassSessionCreateRequest(
			disciplineId,
			topicId,
			cmd.Name,
			ClassType.From(cmd.Type),
			(byte)cmd.MaxMark
		);
		var cls = await _contentService.CreateClassSessionAsync(request, ct);
		await _unitOfWork.SaveChangesAsync(ct);
		return cls.Id;
	}

	public async Task UpdateClassAsync(int teacherId, int disciplineId, int classId, UpdateClassCommand cmd, CancellationToken ct)
	{
		await AuthorizeDisciplineAsync(disciplineId);
		await _contentService.UpdateClassSessionAsync(classId, new ClassSessionUpdateRequest(cmd.Name, ClassType.From(cmd.Type), (byte)cmd.MaxMark), ct);
		await _unitOfWork.SaveChangesAsync(ct);
	}

	public async Task DeleteClassAsync(int teacherId, int disciplineId, int classId, CancellationToken ct)
	{
		await AuthorizeDisciplineAsync(disciplineId);
		await _contentService.DeleteClassSessionAsync(classId, cascadeResources: false, ct);
		await _unitOfWork.SaveChangesAsync(ct);
	}

	public async Task<DisciplineStructureDto> GetDisciplineStructureAsync(int teacherId, int disciplineId, CancellationToken ct)
	{
		await AuthorizeDisciplineAsync(disciplineId);
		// Minimal implementation placeholder: real implementation should project topics/classes/resources.
		return new DisciplineStructureDto
		{
			Header = new DisciplineHeaderDto { DisciplineId = disciplineId },
			Topics = Array.Empty<TopicNodeDto>()
		};
	}

	public async Task<TopicNodeDto?> GetTopicDetailsAsync(int teacherId, int disciplineId, int topicId, CancellationToken ct)
	{
		await AuthorizeDisciplineAsync(disciplineId);
		// Minimal implementation placeholder.
		return null;
	}

	public async Task<int> AttachFileResourceAsync(int teacherId, int disciplineId, int? topicId, int? classId, string displayName, ApplicationLayer.DTOs.Student.FileUploadDto file, CancellationToken ct)
	{
		await AuthorizeDisciplineAsync(disciplineId);

		var saved = await _fileStorage.SaveAsync(file.Content, file.FileName, file.ContentType, ct);

		var req = new ClassResourceCreateRequest(
			disciplineId,
			ResourceType.File,
			displayName,
			topicId,
			classId,
			saved.StoredPath,
			null,
			saved.SizeBytes,
			saved.ContentType,
			teacherId);

		var resource = await _contentService.CreateClassResourceAsync(req, ct);
		await _unitOfWork.SaveChangesAsync(ct);
		return resource.Id;
	}

	public async Task<int> AttachLinkResourceAsync(int teacherId, int disciplineId, int? topicId, int? classId, string displayName, string url, CancellationToken ct)
	{
		await AuthorizeDisciplineAsync(disciplineId);

		var req = new ClassResourceCreateRequest(
			disciplineId,
			ResourceType.Link,
			displayName,
			topicId,
			classId,
			null,
			url,
			null,
			null,
			teacherId);

		var resource = await _contentService.CreateClassResourceAsync(req, ct);
		await _unitOfWork.SaveChangesAsync(ct);
		return resource.Id;
	}

	public async Task RemoveResourceAsync(int teacherId, int disciplineId, int resourceId, CancellationToken ct)
	{
		await AuthorizeDisciplineAsync(disciplineId);
		await _contentService.DeleteClassResourceAsync(resourceId, ct);
		await _unitOfWork.SaveChangesAsync(ct);
	}

	private async Task AuthorizeDisciplineAsync(int disciplineId)
	{
		var user = _httpContextAccessor.HttpContext?.User ?? throw new UnauthorizedAccessException();
		var result = await _authorizationService.AuthorizeAsync(user, disciplineId, "TeacherOwnsDiscipline");
		if (!result.Succeeded) throw new UnauthorizedAccessException();
	}
}


