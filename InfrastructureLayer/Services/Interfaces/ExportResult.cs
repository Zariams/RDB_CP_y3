namespace InfrastructureLayer.Services.Interfaces;

public sealed record ExportResult(string FileName, string ContentType, byte[] Content);

