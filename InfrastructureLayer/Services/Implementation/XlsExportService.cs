using ApplicationLayer.Interfaces.Infrastructure;
using ClosedXML.Excel;
using System.Globalization;
using System.Reflection;

namespace InfrastructureLayer.Services.Implementation;

public sealed class XlsExportService : IXlsExportService
{
    public Task<ExportResult> ExportAsync<T>(IEnumerable<T> rows, string fileNameBase, CancellationToken ct = default)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Sheet1");
        
        var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance).ToArray();
        
        // Write header row
        for (int col = 0; col < properties.Length; col++)
        {
            worksheet.Cell(1, col + 1).Value = properties[col].Name;
            worksheet.Cell(1, col + 1).Style.Font.Bold = true;
        }

        // Write data rows
        int rowIndex = 2;
        foreach (var row in rows)
        {
            for (int col = 0; col < properties.Length; col++)
            {
                var property = properties[col];
                var value = property.GetValue(row);
                
                if (value == null)
                {
                    worksheet.Cell(rowIndex, col + 1).Value = string.Empty;
                }
                else if (value is DateTime dt)
                {
                    worksheet.Cell(rowIndex, col + 1).Value = dt;
                    worksheet.Cell(rowIndex, col + 1).Style.DateFormat.Format = "yyyy-MM-dd HH:mm:ss";
                }
                else if (value is DateTimeOffset dto)
                {
                    worksheet.Cell(rowIndex, col + 1).Value = dto.DateTime;
                    worksheet.Cell(rowIndex, col + 1).Style.DateFormat.Format = "yyyy-MM-dd HH:mm:ss";
                }
                else if (value is byte or short or int or long or decimal or double or float)
                {
                    worksheet.Cell(rowIndex, col + 1).Value = Convert.ToDouble(value);
                }
                else
                {
                    worksheet.Cell(rowIndex, col + 1).Value = value.ToString();
                }
            }
            rowIndex++;
        }

        // Auto-fit columns
        worksheet.Columns().AdjustToContents();

        // Generate file content
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var content = stream.ToArray();
        
        var fileName = $"{fileNameBase}.xlsx";
        var contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        return Task.FromResult(new ExportResult(fileName, contentType, content));
    }
}

