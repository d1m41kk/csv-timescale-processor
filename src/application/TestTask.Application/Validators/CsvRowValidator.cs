using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.AspNetCore.Http;
using TestTask.Application.Models.Entities;

namespace TestTask.Application.Validators;

public class CsvRowValidator
{
    private static readonly DateTime MinDate = new(2000, 1, 1);
    
    public ValidationResult Validate(IFormFile? file)
    {
        if (file == null || file.Length == 0)
            return ValidationResult.Failure("File is empty");
        
        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            return ValidationResult.Failure("File must be CSV format");
        
        var errors = new List<string>();
        var rows = new List<CsvRow>();
        
        try
        {
            using var stream = new StreamReader(file.OpenReadStream());
            
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = ";",
                HasHeaderRecord = true,
                MissingFieldFound = null,
                BadDataFound = null
            };
            
            using var csv = new CsvReader(stream, config);
            
            if (!csv.Read() || !csv.ReadHeader())
                return ValidationResult.Failure("File has no header or is empty");
            
            var rowNumber = 1;
            while (csv.Read())
            {
                rowNumber++;
                
                var dateStr = csv.GetField<string>("Date");
                var execTimeStr = csv.GetField<string>("ExecutionTime");
                var valueStr = csv.GetField<string>("Value");
                
                if (string.IsNullOrWhiteSpace(dateStr) || 
                    string.IsNullOrWhiteSpace(execTimeStr) || 
                    string.IsNullOrWhiteSpace(valueStr))
                {
                    errors.Add($"Row {rowNumber}: Missing required field");
                    continue;
                }
                
                if (!DateTime.TryParse(dateStr, out var date))
                {
                    errors.Add($"Row {rowNumber}: Invalid date format '{dateStr}'");
                    continue;
                }
                
                date = DateTime.SpecifyKind(date, DateTimeKind.Utc);
                
                if (date > DateTime.UtcNow)
                {
                    errors.Add($"Row {rowNumber}: Date cannot be in the future '{date:yyyy-MM-dd}'");
                    continue;
                }
                
                if (date < MinDate)
                {
                    errors.Add($"Row {rowNumber}: Date cannot be before {MinDate:yyyy-MM-dd} '{date:yyyy-MM-dd}'");
                    continue;
                }
                
                if (!double.TryParse(execTimeStr, NumberStyles.Any, 
                    CultureInfo.InvariantCulture, out var execTime))
                {
                    errors.Add($"Row {rowNumber}: Invalid execution time format '{execTimeStr}'");
                    continue;
                }
                
                if (execTime < 0)
                {
                    errors.Add($"Row {rowNumber}: Execution time cannot be negative '{execTime}'");
                    continue;
                }
                
                if (!double.TryParse(valueStr, NumberStyles.Any, 
                    CultureInfo.InvariantCulture, out var value))
                {
                    errors.Add($"Row {rowNumber}: Invalid value format '{valueStr}'");
                    continue;
                }
                
                if (value < 0)
                {
                    errors.Add($"Row {rowNumber}: Value cannot be negative '{value}'");
                    continue;
                }
                
                rows.Add(new CsvRow
                {
                    Date = date,
                    ExecutionTime = execTime,
                    Value = value
                });
            }
            
            if (rows.Count is < 1 or > 10000)
            {
                errors.Add($"Row count {rows.Count} is not between 1 and 10000");
                return ValidationResult.Failure(errors, rows.Count);
            }
            
            if (errors.Any())
                return ValidationResult.Failure(errors, rows.Count);
            
            return ValidationResult.Success(rows.Count);
        }
        catch (Exception ex)
        {
            return ValidationResult.Failure($"CSV parsing error: {ex.Message}");
        }
    }
}