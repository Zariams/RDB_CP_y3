using System.Threading;
using System.Threading.Tasks;
using DomainLayer.Entities;
using DomainLayer.ValueObjects;

namespace DomainLayer.Interfaces.Services;

public interface IEnrollmentService
{
    Task<Student> EnrollStudentAsync(StudentEnrollmentRequest request, CancellationToken cancellationToken = default);
    Task<Student> UpdateStudentAsync(StudentUpdateRequest request, CancellationToken cancellationToken = default);
    Task<Student> TransferStudentAsync(StudentTransferRequest request, CancellationToken cancellationToken = default);
    Task<Student?> GetStudentAsync(int studentId, CancellationToken cancellationToken = default);
    Task ExpelStudentAsync(StudentExpulsionRequest request, CancellationToken cancellationToken = default);
}


