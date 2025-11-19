using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace InfrastructureLayer.Services.Interfaces;

public interface ICsvExportService
{
    Task<ExportResult> ExportAsync<T>(IEnumerable<T> rows, string fileNameBase, CancellationToken ct = default);
}

