using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using InfrastructureLayer.Services.Interfaces;
using InfrastructureLayer.Settings;
using Microsoft.Extensions.Options;

namespace InfrastructureLayer.Services.Implementation;

public sealed class LocalFileStorageService : IFileStorageService
{
	private readonly string _root;

	public LocalFileStorageService(IOptions<StorageSettings> options)
	{
		var configured = options.Value.RootPath;
		_root = string.IsNullOrWhiteSpace(configured)
			? Path.Combine(AppContext.BaseDirectory, "Storage")
			: configured!;

		Directory.CreateDirectory(_root);
	}

	public async Task<FileSaveResult> SaveAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default)
	{
		var safeName = Path.GetFileName(fileName);
		var subdir = DateTime.UtcNow.ToString("yyyyMMdd");
		var dir = Path.Combine(_root, subdir);
		Directory.CreateDirectory(dir);

		var unique = $"{Guid.NewGuid():N}_{safeName}";
		var fullPath = Path.Combine(dir, unique);

		await using (var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
		{
			await content.CopyToAsync(fs, cancellationToken);
			await fs.FlushAsync(cancellationToken);
		}

		var info = new FileInfo(fullPath);
		return new FileSaveResult
		{
			StoredPath = fullPath,
			SizeBytes = info.Length,
			ContentType = contentType
		};
	}

	public Task<Stream> OpenReadAsync(string storedPath, CancellationToken cancellationToken = default)
	{
		var fs = (Stream)new FileStream(storedPath, FileMode.Open, FileAccess.Read, FileShare.Read);
		return Task.FromResult(fs);
	}
}


