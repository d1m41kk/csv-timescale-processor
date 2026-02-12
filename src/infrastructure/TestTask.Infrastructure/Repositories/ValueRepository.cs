using Microsoft.EntityFrameworkCore;
using TestTask.Application.Abstractions.Repositories;
using TestTask.Application.Models.Entities;
using TestTask.Infrastructure.Contexts;

namespace TestTask.Infrastructure.Repositories;

public class ValueRepository : IValueRepository
{
    private readonly ApplicationContext _context;

    public ValueRepository(ApplicationContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ValueRecord>> GetLastByFilenameAsync(
        string filename, 
        int count,
        CancellationToken cancellationToken)
    {
        return await _context.ValueRecords
            .Where(value => value.FileName == filename)
            .OrderByDescending(value => value.StartDate)
            .Take(count)
            .ToListAsync(cancellationToken: cancellationToken);
    }
    
    public async Task AddRangeAsync(IEnumerable<ValueRecord> values)
    {
        await _context.ValueRecords.AddRangeAsync(values);
        await _context.SaveChangesAsync();
    }
    
    public async Task DeleteByFileNameAsync(string fileName)
    {
        var values = await _context.ValueRecords
            .Where(v => v.FileName == fileName)
            .ToListAsync();
            
        _context.ValueRecords.RemoveRange(values);
        await _context.SaveChangesAsync();
    }
}