using Microsoft.AspNetCore.Http;
using TestTask.Application.Models.Entities;
using TestTask.Application.Models.Queries;

namespace TestTask.Application.Abstractions.Services;

public interface ICsvService
{
    Task<(List<ValueRecord> Values, ResultRecord? Result, ValidationResult Validation)>
        ProcessCsvAsync(IFormFile file, CancellationToken cancellationToken = default);

    Task<IEnumerable<ResultRecord>> GetFilteredResultsAsync(
        QueryFilteredResults query,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<ValueRecord>> GetLastValuesAsync(
        string fileName,
        CancellationToken cancellationToken = default);
}