using Microsoft.AspNetCore.Mvc;
using TestTask.Application.Abstractions.Services;
using TestTask.Application.Models.Entities;
using TestTask.Application.Models.Queries;

namespace TestTask.Presentation.Controllers;

[ApiController]
[Route("api")]
public class TimescaleController : ControllerBase
{
    private readonly ICsvService _csvService;

    public TimescaleController(ICsvService csvService)
    {
        _csvService = csvService;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> UploadCsv(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { error = "File is empty" });

        var (values, result, validation) = await _csvService.ProcessCsvAsync(file, cancellationToken);

        if (!validation.IsValid)
        {
            return BadRequest(new
            {
                error = "Validation failed",
                errors = validation.Errors,
                rowCount = validation.RowCount
            });
        }

        return Ok(new
        {
            message = "File processed successfully",
            fileName = file.FileName,
            rowsProcessed = values.Count,
            statistics = result
        });
    }
    
    [HttpGet("results")]
    [ProducesResponseType(typeof(IEnumerable<ResultRecord>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IEnumerable<ResultRecord>>> GetResults(
        [FromQuery] string? fileName = null,
        [FromQuery] DateTime? startDateFrom = null,
        [FromQuery] DateTime? startDateTo = null,
        [FromQuery] double? avgValueFrom = null,
        [FromQuery] double? avgValueTo = null,
        [FromQuery] double? avgExecTimeFrom = null,
        [FromQuery] double? avgExecTimeTo = null,
        CancellationToken cancellationToken = default)
    {
        var query = new QueryFilteredResults
        {
            FileName = fileName,
            StartDateFrom = startDateFrom,
            StartDateTo = startDateTo,
            AvgValueFrom = avgValueFrom,
            AvgValueTo = avgValueTo,
            AvgExecTimeFrom = avgExecTimeFrom,
            AvgExecTimeTo = avgExecTimeTo
        };

        var results = await _csvService.GetFilteredResultsAsync(query, cancellationToken);
        return Ok(results);
    }
    
    [HttpGet("values/last/{fileName}")]
    public async Task<IActionResult> GetLastValues(
        string fileName, 
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return BadRequest(new { error = "FileName cannot be empty" });

        var values = await _csvService.GetLastValuesAsync(fileName, cancellationToken);

        var valueRecords = values as ValueRecord[] ?? values.ToArray();
        if (valueRecords.Length == 0)
        {
            return NotFound(new { error = $"No values found for file '{fileName}'" });
        }

        return Ok(new
        {
            fileName,
            count = valueRecords.Length,
            values = valueRecords
        });
    }
}