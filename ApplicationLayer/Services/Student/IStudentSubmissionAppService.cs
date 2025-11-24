using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ApplicationLayer.DTOs.Student;
using Microsoft.AspNetCore.Components.Forms;

namespace ApplicationLayer.Services.Student;

public interface IStudentSubmissionAppService
{
	Task<PagedResult<StudentSubmissionListItemDto>> GetMySubmissionsAsync(int studentId, SubmissionFilter filter, CancellationToken cancellationToken = default);
	Task<StudentSubmissionDetailDto?> GetSubmissionByClassAsync(int studentId, int classId, CancellationToken cancellationToken = default);
	Task<int> CreateTextSubmissionAsync(int studentId, int classId, string text, CancellationToken cancellationToken = default);
	Task<int> CreateFileSubmissionAsync(int studentId, int classId, FileUploadDto file, CancellationToken cancellationToken = default);
	Task<int> CreateSubmissionAsync(int studentId, int classId, string? textAnswer, IReadOnlyList<IBrowserFile> files, CancellationToken cancellationToken = default);
	Task RemoveSubmissionAsync(int studentId, int submissionId, CancellationToken cancellationToken = default);
}


