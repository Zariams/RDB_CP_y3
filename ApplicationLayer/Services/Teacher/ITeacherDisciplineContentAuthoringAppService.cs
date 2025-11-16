using ApplicationLayer.DTOs.Public.Teacher;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace ApplicationLayer.Services.Teacher
{
	public interface ITeacherDisciplineContentAuthoringAppService
	{
		// Authoring
		Task<int> CreateTopicAsync(int teacherId, int disciplineId, CreateTopicCommand cmd, CancellationToken ct);
		Task UpdateTopicAsync(int teacherId, int disciplineId, int topicId, UpdateTopicCommand cmd, CancellationToken ct);
		Task DeleteTopicAsync(int teacherId, int disciplineId, int topicId, CancellationToken ct);

		Task<int> CreateClassAsync(int teacherId, int disciplineId, int topicId, CreateClassCommand cmd, CancellationToken ct);
		Task UpdateClassAsync(int teacherId, int disciplineId, int classId, UpdateClassCommand cmd, CancellationToken ct);
		Task DeleteClassAsync(int teacherId, int disciplineId, int classId, CancellationToken ct);

		// Resources (file operations)
		Task<int> AttachFileResourceAsync(int teacherId, int disciplineId, int? topicId, int? classId, string displayName, ApplicationLayer.DTOs.Student.FileUploadDto file, CancellationToken ct);
		Task<int> AttachLinkResourceAsync(int teacherId, int disciplineId, int? topicId, int? classId, string displayName, string url, CancellationToken ct);
		Task RemoveResourceAsync(int teacherId, int disciplineId, int resourceId, CancellationToken ct);

		// Viewing structure
		Task<DisciplineStructureDto> GetDisciplineStructureAsync(int teacherId, int disciplineId, CancellationToken ct);
		Task<TopicNodeDto?> GetTopicDetailsAsync(int teacherId, int disciplineId, int topicId, CancellationToken ct);
	}
}


