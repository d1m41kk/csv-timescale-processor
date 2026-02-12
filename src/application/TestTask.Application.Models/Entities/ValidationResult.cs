namespace TestTask.Application.Models.Entities;

public class ValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public int RowCount { get; set; }
    
    public static ValidationResult Success(int rowCount) => new()
    {
        IsValid = true,
        RowCount = rowCount,
        Errors = []
    };
    
    public static ValidationResult Failure(string error, int rowCount = 0) => new()
    {
        IsValid = false,
        RowCount = rowCount,
        Errors = [error]
    };
    
    public static ValidationResult Failure(List<string> errors, int rowCount = 0) => new()
    {
        IsValid = false,
        RowCount = rowCount,
        Errors = errors
    };
}