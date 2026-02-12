using Microsoft.EntityFrameworkCore;
using TestTask.Application.Abstractions.Repositories;
using TestTask.Application.Models.Entities;
using TestTask.Application.Models.Queries;
using TestTask.Infrastructure.Contexts;

namespace TestTask.Infrastructure.Repositories;

public class ResultRepository : IResultRepository
{
    private readonly ApplicationContext _context;

    public ResultRepository(ApplicationContext context)
    {
        _context = context;
    }

    public async Task<ResultRecord?> GetByFilenameAsync(string filename, CancellationToken cancellationToken)
    {
        return await _context.ResultRecords
            .FirstOrDefaultAsync(result => result.FileName == filename, cancellationToken);
    }

    public async Task<IEnumerable<ResultRecord>> GetFilteredResultsAsync(
        QueryFilteredResults results,
        CancellationToken cancellationToken)
    {
        var query = _context.ResultRecords.AsQueryable();
        if (!string.IsNullOrEmpty(results.FileName))
            query = query.Where(r => r.FileName.Contains(results.FileName));
            
        if (results.StartDateFrom.HasValue)
            query = query.Where(r => r.StartDate >= results.StartDateFrom.Value);
            
        if (results.StartDateTo.HasValue)
            query = query.Where(r => r.StartDate <= results.StartDateTo.Value);
            
        if (results.AvgValueFrom.HasValue)
            query = query.Where(r => r.AverageValue >= results.AvgValueFrom.Value);
            
        if (results.AvgValueTo.HasValue)
            query = query.Where(r => r.AverageValue <= results.AvgValueTo.Value);
            
        if (results.AvgExecTimeFrom.HasValue)
            query = query.Where(r => r.AverageExecutionTime >= results.AvgExecTimeFrom.Value);
            
        if (results.AvgExecTimeTo.HasValue)
            query = query.Where(r => r.AverageExecutionTime <= results.AvgExecTimeTo.Value);
            
        return await query.OrderBy(r => r.StartDate).ToListAsync(cancellationToken: cancellationToken);
    }
    
    public async Task AddOrUpdateAsync(ResultRecord result, CancellationToken cancellationToken)
    {
        var existing = await GetByFilenameAsync(result.FileName, cancellationToken);
        
        if (existing != null)
        {
            var updated = result with
            {
                Id = existing.Id,
                CreatedAt = existing.CreatedAt,
                UpdatedAt = DateTime.UtcNow
            };
            _context.Entry(existing).CurrentValues.SetValues(updated);
        }
        else
        {
            var newResult = result with
            {
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            await _context.ResultRecords.AddAsync(newResult, cancellationToken);
        }
        
        await _context.SaveChangesAsync(cancellationToken);
    }
}