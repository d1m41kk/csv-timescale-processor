using TestTask.Application.Models.Entities;
using TestTask.Application.Models.Queries;

namespace TestTask.Application.Abstractions.Repositories;

public interface IResultRepository
{
    Task<ResultRecord?> GetByFilenameAsync(string filename, CancellationToken cancellationToken);

    Task<IEnumerable<ResultRecord>> GetFilteredResultsAsync(
        QueryFilteredResults results,
        CancellationToken cancellationToken);

    Task AddOrUpdateAsync(ResultRecord result, CancellationToken cancellationToken);
    
}