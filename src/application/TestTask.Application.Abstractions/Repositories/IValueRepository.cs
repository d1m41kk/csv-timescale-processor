using TestTask.Application.Models.Entities;

namespace TestTask.Application.Abstractions.Repositories;

public interface IValueRepository
{
    Task<IEnumerable<ValueRecord>> GetLastByFilenameAsync(
        string filename,
        int count,
        CancellationToken cancellationToken);

    Task AddRangeAsync(IEnumerable<ValueRecord> values);

    Task DeleteByFileNameAsync(string fileName);
}