using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace ApplicationLayer.Interfaces.Infrastructure;

/// <summary>
/// Service for storing and retrieving files.
/// </summary>
public interface IFileStorageService
{
	Task<FileSaveResult> SaveAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default);
	Task<Stream> OpenReadAsync(string storedPath, CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of file save operation.
/// </summary>
public sealed class FileSaveResult
{
	public string StoredPath { get; set; } = string.Empty;
	public long SizeBytes { get; set; }
	public string ContentType { get; set; } = "application/octet-stream";
}

