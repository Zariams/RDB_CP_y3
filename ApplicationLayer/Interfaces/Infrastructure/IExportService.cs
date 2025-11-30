using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ApplicationLayer.Interfaces.Infrastructure;

/// <summary>
/// Base interface for export services. All export services share the same input and output structure.
/// </summary>
public interface IExportService
{
    Task<ExportResult> ExportAsync<T>(IEnumerable<T> rows, string fileNameBase, CancellationToken ct = default);
}

/// <summary>
/// Result of export operation.
/// </summary>
public sealed record ExportResult(string FileName, string ContentType, byte[] Content);

