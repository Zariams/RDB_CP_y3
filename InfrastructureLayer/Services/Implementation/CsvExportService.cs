using InfrastructureLayer.Services.Interfaces;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace InfrastructureLayer.Services.Implementation;

public sealed class CsvExportService : ICsvExportService
{
    public Task<ExportResult> ExportAsync<T>(IEnumerable<T> rows, string fileNameBase, CancellationToken ct = default)
    {
        var csv = new StringBuilder();
        var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);

        // Write header
        var header = string.Join(",", properties.Select(p => EscapeCsvField(p.Name)));
        csv.AppendLine(header);

        // Write rows
        foreach (var row in rows)
        {
            var values = properties.Select(p =>
            {
                var value = p.GetValue(row);
                if (value == null) return string.Empty;
                
                // Handle special types
                if (value is DateTime dt)
                    return EscapeCsvField(dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                if (value is DateTimeOffset dto)
                    return EscapeCsvField(dto.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                if (value is decimal or double or float)
                    return EscapeCsvField(value.ToString() ?? string.Empty);
                
                return EscapeCsvField(value.ToString() ?? string.Empty);
            });
            csv.AppendLine(string.Join(",", values));
        }

        var content = Encoding.UTF8.GetBytes(csv.ToString());
        var fileName = $"{fileNameBase}.csv";
        var contentType = "text/csv";

        return Task.FromResult(new ExportResult(fileName, contentType, content));
    }

    private static string EscapeCsvField(string field)
    {
        if (string.IsNullOrEmpty(field))
            return string.Empty;

        // If field contains comma, quote, or newline, wrap in quotes and escape quotes
        if (field.Contains(',') || field.Contains('"') || field.Contains('\n') || field.Contains('\r'))
        {
            return $"\"{field.Replace("\"", "\"\"")}\"";
        }

        return field;
    }
}

