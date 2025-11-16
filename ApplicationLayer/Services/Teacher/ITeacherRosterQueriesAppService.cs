using ApplicationLayer.DTOs.Public.Teacher;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace ApplicationLayer.Services.Teacher
{
	public interface ITeacherRosterQueriesAppService
	{
		Task<IReadOnlyList<TeacherDisciplineListItemDto>> GetMyDisciplinesAsync(int teacherId, CancellationToken ct);
		Task<IReadOnlyList<OrganizationNodeDto>> GetMyOrganizationScopesAsync(int teacherId, CancellationToken ct);
	}
}


