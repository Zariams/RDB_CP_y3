using ApplicationLayer.DTOs.Public.Teacher;
using System.Threading;
using System.Threading.Tasks;

namespace ApplicationLayer.Services.Teacher
{
	public interface ITeacherDisciplineDashboardAppService
	{
		Task<TeacherDisciplineDashboardDto> GetDashboardAsync(int teacherId, int disciplineId, bool onlyCurrentSemester, CancellationToken ct);
	}
}


