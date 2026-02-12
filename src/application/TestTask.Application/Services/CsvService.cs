using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.AspNetCore.Http;
using TestTask.Application.Abstractions.Repositories;
using TestTask.Application.Abstractions.Services;
using TestTask.Application.Models.Entities;
using TestTask.Application.Models.Queries;

namespace TestTask.Application.Services;

public class CsvService : ICsvService
{
    private readonly IValueRepository _valueRepository;
    private readonly IResultRepository _resultRepository;
    private static readonly DateTime MinDate = new(2000, 1, 1);

    public CsvService(
        IValueRepository valueRepository,
        IResultRepository resultRepository)
    {
        _valueRepository = valueRepository;
        _resultRepository = resultRepository;
    }

    public async Task<(List<ValueRecord> Values, ResultRecord? Result, ValidationResult Validation)>
        ProcessCsvAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        var validation = await ValidateCsvAsync(file, cancellationToken);

        if (!validation.IsValid)
        {
            return ([], null, validation);
        }

        var rows = await ParseCsvAsync(file, cancellationToken);
        var values = MapToValueRecords(rows, file.FileName);
        var result = CalculateResult(values, file.FileName);

        try
        {
            await _valueRepository.DeleteByFileNameAsync(file.FileName);
            await _valueRepository.AddRangeAsync(values);
            await _resultRepository.AddOrUpdateAsync(result, cancellationToken);

            return (values, result, validation);
        }
        catch (Exception ex)
        {
            return ([], null,
                ValidationResult.Failure($"Database error: {ex.Message}"));
        }
    }

    public async Task<IEnumerable<ResultRecord>> GetFilteredResultsAsync(
        QueryFilteredResults query,
        CancellationToken cancellationToken = default)
    {
        return await _resultRepository.GetFilteredResultsAsync(query, cancellationToken);
    }

    public async Task<IEnumerable<ValueRecord>> GetLastValuesAsync(
        string fileName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return new List<ValueRecord>();

        return await _valueRepository.GetLastByFilenameAsync(fileName, 10, cancellationToken);
    }

    private static Task<ValidationResult> ValidateCsvAsync(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return Task.FromResult(ValidationResult.Failure("File is empty"));

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(ValidationResult.Failure("File must be csv format"));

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
                return Task.FromResult(ValidationResult.Failure("File has no header or is empty"));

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

            if (rows.Count < 1 || rows.Count > 10000)
            {
                errors.Add($"Row count {rows.Count} is not between 1 and 10000");
                return Task.FromResult(ValidationResult.Failure(errors, rows.Count));
            }

            return Task.FromResult(errors.Any()
                ? ValidationResult.Failure(errors, rows.Count)
                : ValidationResult.Success(rows.Count));
        }
        catch (Exception ex)
        {
            return Task.FromResult(ValidationResult.Failure($"CSV parsing error: {ex.Message}"));
        }
    }

    private static async Task<List<CsvRow>> ParseCsvAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var rows = new List<CsvRow>();

        using var stream = new StreamReader(file.OpenReadStream());

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = ";",
            HasHeaderRecord = true
        };

        using var csv = new CsvReader(stream, config);

        await csv.ReadAsync();
        csv.ReadHeader();

        while (await csv.ReadAsync())
        {
            var dateStr = csv.GetField<string>("Date");
            if (dateStr != null)
            {
                var date = DateTime.Parse(dateStr, CultureInfo.InvariantCulture);
                date = DateTime.SpecifyKind(date, DateTimeKind.Utc);
                var row = new CsvRow
                {
                    Date = date,
                    ExecutionTime = csv.GetField<double>("ExecutionTime"),
                    Value = csv.GetField<double>("Value")
                };

                rows.Add(row);
            }
        }

        return rows;
    }

    private static List<ValueRecord> MapToValueRecords(List<CsvRow> rows, string fileName)
    {
        return rows.Select(row => new ValueRecord(
            0,
            fileName,
            row.Date,
            row.ExecutionTime,
            row.Value,
            DateTime.UtcNow
        )).ToList();
    }

    private ResultRecord CalculateResult(List<ValueRecord> values, string fileName)
    {
        var valueList = values.Select(v => v.Value).ToList();

        return new ResultRecord(
            0,
            fileName,
            values.Min(v => v.StartDate),
            (values.Max(v => v.StartDate) - values.Min(v => v.StartDate)).TotalSeconds,
            values.Average(v => v.ExecutionTime),
            values.Average(v => v.Value),
            CalculateMedian(valueList),
            values.Max(v => v.Value),
            values.Min(v => v.Value),
            DateTime.UtcNow,
            DateTime.UtcNow
        );
    }

    private static double CalculateMedian(List<double> values)
    {
        if (values.Count == 0)
            return 0;

        var sorted = values.OrderBy(x => x).ToList();
        var count = sorted.Count;

        return count % 2 == 0
            ? (sorted[count / 2 - 1] + sorted[count / 2]) / 2
            : sorted[count / 2];
    }
}