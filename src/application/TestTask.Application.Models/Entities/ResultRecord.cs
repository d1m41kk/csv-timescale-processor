namespace TestTask.Application.Models.Entities;

public record ResultRecord(
    long Id,
    string FileName,
    DateTime StartDate,
    double DeltaTimeSeconds,
    double AverageExecutionTime,
    double AverageValue,
    double MedianValue,
    double MaxValue,
    double MinValue,
    DateTime CreatedAt,
    DateTime UpdatedAt);