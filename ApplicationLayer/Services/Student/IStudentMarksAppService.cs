using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ApplicationLayer.DTOs.Student;

namespace ApplicationLayer.Services.Student;

public interface IStudentMarksAppService
{
	Task<IReadOnlyList<ClassMarkDto>> GetMyClassMarksAsync(int studentId, CancellationToken cancellationToken = default);
	Task<IReadOnlyList<ClassMarkDto>> GetMyClassMarksByClassAsync(int studentId, int classId, CancellationToken cancellationToken = default);
	Task<IReadOnlyList<DisciplineMarkDto>> GetMyDisciplineMarksAsync(int studentId, CancellationToken cancellationToken = default);
	Task<IReadOnlyList<DisciplineMarkDto>> GetMyDisciplineMarksByDisciplineAsync(int studentId, int disciplineId, CancellationToken cancellationToken = default);
}


