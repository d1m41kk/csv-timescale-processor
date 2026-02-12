namespace TestTask.Application.Models.Queries;

public record QueryFilteredResults(
    string? FileName = null,
    DateTime? StartDateFrom = null,
    DateTime? StartDateTo = null,
    double? AvgValueFrom = null,
    double? AvgValueTo = null,
    double? AvgExecTimeFrom = null,
    double? AvgExecTimeTo = null);