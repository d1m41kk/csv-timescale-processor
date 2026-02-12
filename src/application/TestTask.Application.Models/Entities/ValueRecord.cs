namespace TestTask.Application.Models.Entities;

public record ValueRecord(
    long Id,
    string FileName,
    DateTime StartDate,
    double ExecutionTime,
    double Value,
    DateTime CreatedAt);