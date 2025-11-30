using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ApplicationLayer.DTOs.Student;
using ApplicationLayer.Interfaces.Infrastructure;
using DomainLayer.Interfaces.Services;
using DomainLayer.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Http;

namespace ApplicationLayer.Services.Student.Impl;

public sealed class StudentSubmissionAppService : IStudentSubmissionAppService
{
	private readonly IAuthorizationService _authorization;
	private readonly IHttpContextAccessor _httpContextAccessor;
	private readonly IStudentSubmissionService _submissionService;
	private readonly IFileStorageService _fileStorage;
	private readonly DomainLayer.Interfaces.IUnitOfWork _unitOfWork;

	public StudentSubmissionAppService(
		IAuthorizationService authorization,
		IHttpContextAccessor httpContextAccessor,
		IStudentSubmissionService submissionService,
		IFileStorageService fileStorage,
		DomainLayer.Interfaces.IUnitOfWork unitOfWork)
	{
		_authorization = authorization;
		_httpContextAccessor = httpContextAccessor;
		_submissionService = submissionService;
		_fileStorage = fileStorage;
		_unitOfWork = unitOfWork;
	}

	public async Task<PagedResult<StudentSubmissionListItemDto>> GetMySubmissionsAsync(int studentId, SubmissionFilter filter, CancellationToken cancellationToken = default)
	{
		var user = _httpContextAccessor.HttpContext?.User;
		await _authorization.AuthorizeAsync(user!, new { studentId }, "StudentCanViewOwnSubmissions");

		IReadOnlyList<StudentSubmissionSummary> list;

		if (filter.DisciplineId.HasValue)
		{
			list = await _submissionService.GetSubmissionsByDisciplineForStudentAsync(filter.DisciplineId.Value, studentId, cancellationToken);
		}
		else
		{
			list = await _submissionService.GetSubmissionsByStudentAsync(studentId, cancellationToken);
		}

		var ordered = list
			.OrderByDescending(s => s.SubmittedAtUtc)
			.ToList();

		var total = ordered.Count;
		var skip = Math.Max(0, (filter.Page - 1) * filter.PageSize);
		var pageItems = ordered.Skip(skip).Take(filter.PageSize).Select(s => new StudentSubmissionListItemDto
		{
			SubmissionId = s.SubmissionId,
			ClassId = s.ClassId,
			DisciplineId = s.DisciplineId,
			ClassName = s.ClassName,
			DisciplineName = s.DisciplineName,
			IsGraded = s.IsGraded,
			Grade = s.Grade,
			GradeNational = s.GradeNational,
			SubmittedAtUtc = s.SubmittedAtUtc
		}).ToList();

		return new PagedResult<StudentSubmissionListItemDto>
		{
			Total = total,
			Items = pageItems
		};
	}

	public async Task<int> CreateTextSubmissionAsync(int studentId, int classId, string text, CancellationToken cancellationToken = default)
	{
		var user = _httpContextAccessor.HttpContext?.User;
		await _authorization.AuthorizeAsync(user!, new { studentId }, "StudentOwnsData");
		await _authorization.AuthorizeAsync(user!, classId, "StudentCanSubmitToClass");

		var request = new StudentSubmissionCreateRequest(
			studentId,
			classId,
			string.IsNullOrWhiteSpace(text) ? null : text.Trim(),
			Array.Empty<StudentSubmissionAttachmentRequest>());

		var submission = await _submissionService.CreateSubmissionAsync(request, cancellationToken);
		await _unitOfWork.SaveChangesAsync(cancellationToken);
		return submission.Id;
	}

	public async Task<int> CreateFileSubmissionAsync(int studentId, int classId, FileUploadDto file, CancellationToken cancellationToken = default)
	{
		var user = _httpContextAccessor.HttpContext?.User;
		await _authorization.AuthorizeAsync(user!, new { studentId }, "StudentOwnsData");
		await _authorization.AuthorizeAsync(user!, classId, "StudentCanSubmitToClass");

		var saved = await _fileStorage.SaveAsync(file.Content, file.FileName, file.ContentType, cancellationToken);

		var attachments = new List<StudentSubmissionAttachmentRequest>
		{
			new(file.FileName, saved.StoredPath, saved.ContentType, saved.SizeBytes)
		};

		var request = new StudentSubmissionCreateRequest(
			studentId,
			classId,
			null,
			attachments);

		var submission = await _submissionService.CreateSubmissionAsync(request, cancellationToken);
		await _unitOfWork.SaveChangesAsync(cancellationToken);
		return submission.Id;
	}

	public async Task<StudentSubmissionDetailDto?> GetSubmissionByClassAsync(int studentId, int classId, CancellationToken cancellationToken = default)
	{
		var user = _httpContextAccessor.HttpContext?.User;
		await _authorization.AuthorizeAsync(user!, new { studentId }, "StudentCanViewOwnSubmissions");

		var submissions = await _submissionService.GetSubmissionsByClassForStudentAsync(classId, studentId, cancellationToken);
		var submission = submissions.OrderByDescending(s => s.SubmittedAtUtc).FirstOrDefault();

		if (submission == null)
		{
			return null;
		}

		return new StudentSubmissionDetailDto
		{
			SubmissionId = submission.SubmissionId,
			ClassId = submission.ClassId,
			TextAnswer = submission.TextAnswer,
			SubmittedAtUtc = submission.SubmittedAtUtc,
			Attachments = submission.Attachments.Select(a => new StudentSubmissionAttachmentDetailDto
			{
				AttachmentId = a.AttachmentId,
				FileName = a.FileName,
				ContentType = a.ContentType
			}).ToList()
		};
	}

	public async Task<int> CreateSubmissionAsync(int studentId, int classId, string? textAnswer, IReadOnlyList<IBrowserFile> files, CancellationToken cancellationToken = default)
	{
		var user = _httpContextAccessor.HttpContext?.User;
		await _authorization.AuthorizeAsync(user!, new { studentId }, "StudentOwnsData");
		await _authorization.AuthorizeAsync(user!, classId, "StudentCanSubmitToClass");

		var attachments = new List<StudentSubmissionAttachmentRequest>();

		// Process files if any
		if (files != null && files.Count > 0)
		{
			foreach (var file in files)
			{
				using var stream = file.OpenReadStream(maxAllowedSize: 10 * 1024 * 1024); // 10MB per file
				var saved = await _fileStorage.SaveAsync(stream, file.Name, file.ContentType, cancellationToken);
				attachments.Add(new StudentSubmissionAttachmentRequest(
					file.Name,
					saved.StoredPath,
					saved.ContentType,
					saved.SizeBytes));
			}
		}

		var request = new StudentSubmissionCreateRequest(
			studentId,
			classId,
			string.IsNullOrWhiteSpace(textAnswer) ? null : textAnswer.Trim(),
			attachments);

		var submission = await _submissionService.CreateSubmissionAsync(request, cancellationToken);
		await _unitOfWork.SaveChangesAsync(cancellationToken);
		return submission.Id;
	}

	public async Task RemoveSubmissionAsync(int studentId, int submissionId, CancellationToken cancellationToken = default)
	{
		var user = _httpContextAccessor.HttpContext?.User;
		await _authorization.AuthorizeAsync(user!, new { studentId }, "StudentOwnsData");

		// Ownership is enforced in domain by matching student on remove path via fetch + checks;
		// here we only ensure caller is the same student.
		await _submissionService.RemoveSubmissionAsync(submissionId, cancellationToken);
		await _unitOfWork.SaveChangesAsync(cancellationToken);
	}
}


