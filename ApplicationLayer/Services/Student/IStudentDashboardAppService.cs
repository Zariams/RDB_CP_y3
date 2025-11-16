using System.Threading;
using System.Threading.Tasks;
using ApplicationLayer.DTOs.Student;

namespace ApplicationLayer.Services.Student;

public interface IStudentDashboardAppService
{
	Task<StudentDashboardDto> GetDashboardAsync(int studentId, CancellationToken cancellationToken = default);
}


