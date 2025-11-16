using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ApplicationLayer.DTOs.Student;

namespace ApplicationLayer.Services.Student;

public interface IStudentDisciplineBrowseAppService
{
	Task<IReadOnlyList<StudentDisciplineListItemDto>> GetMyDisciplinesAsync(int studentId, bool onlyCurrentSemester, CancellationToken cancellationToken = default);
	Task<DisciplineContentDto> GetDisciplineContentAsync(int studentId, int disciplineId, CancellationToken cancellationToken = default);
}


