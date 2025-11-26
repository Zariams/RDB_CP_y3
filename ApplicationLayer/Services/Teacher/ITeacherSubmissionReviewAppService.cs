using ApplicationLayer.DTOs.Public.Teacher;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace ApplicationLayer.Services.Teacher
{
	public interface ITeacherSubmissionReviewAppService
	{
		Task<PagedResult<TeacherSubmissionListItemDto>> GetSubmissionsAsync(int teacherId, SubmissionTeacherFilter filter, CancellationToken ct);
		Task<TeacherSubmissionDetailDto> GetSubmissionAsync(int teacherId, int submissionId, CancellationToken ct);
		Task<ClassGradingDto> GetClassGradingAsync(int teacherId, int disciplineId, int classId, CancellationToken ct);
		Task GradeSubmissionAsync(int teacherId, int submissionId, RecordClassMarkCommand cmd, CancellationToken ct);
		Task RecordClassMarkWithoutSubmissionAsync(int teacherId, RecordClassMarkCommand cmd, CancellationToken ct);
		Task UpdateGradeAsync(int teacherId, int submissionId, UpdateClassMarkCommand cmd, CancellationToken ct);
		Task RemoveGradeAsync(int teacherId, int submissionId, CancellationToken ct);
	}
}


