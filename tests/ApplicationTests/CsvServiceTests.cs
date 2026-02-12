using FluentAssertions;
using Microsoft.AspNetCore.Http;
using NSubstitute;
using TestTask.Application.Abstractions.Repositories;
using TestTask.Application.Abstractions.Services;
using TestTask.Application.Models.Entities;
using TestTask.Application.Services;
using Xunit;

namespace ApplicationTests;

public class CsvServiceTests
{
    private readonly ICsvService _service;
    private readonly IValueRepository _valueRepository;
    private readonly IResultRepository _resultRepository;

    public CsvServiceTests()
    {
        _valueRepository = Substitute.For<IValueRepository>();
        _resultRepository = Substitute.For<IResultRepository>();
        _service = new CsvService(_valueRepository, _resultRepository);
    }

    [Fact]
    public async Task ProcessCsvAsync_WithValidFile_ShouldSaveAndReturnResult()
    {
        // Arrange
        var file = CreateValidCsvFile("test.csv");
        
        // Act
        var (value, result, validationResult) = await _service.ProcessCsvAsync(file);
        
        //Assert
        validationResult.IsValid.Should().BeTrue();
        value.Should().NotBeEmpty();
        value.Should().HaveCount(3);
        result.Should().NotBeNull();
        result.FileName.Should().Be("test.csv");
        result.AverageValue.Should().Be(42.5);
        result.MedianValue.Should().Be(42.5);
        result.MinValue.Should().Be(41.9);
        result.MaxValue.Should().Be(43.1);
        
        await _valueRepository.Received(1).DeleteByFileNameAsync("test.csv");
        await _valueRepository.Received(1).AddRangeAsync(Arg.Any<IEnumerable<ValueRecord>>());
        await _resultRepository.Received(1).AddOrUpdateAsync(Arg.Any<ResultRecord>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ProcessCsvAsync_WithEmptyFile_ShouldReturnValidationFailure()
    {
        // Arrange
        IFormFile? file = null;
        // Act
        var (value, result, validationResult) = await _service.ProcessCsvAsync(file);
        // Assert
        validationResult.IsValid.Should().BeFalse();
        result.Should().BeNull();
        await _valueRepository.DidNotReceive().DeleteByFileNameAsync("test.csv");
        await _valueRepository.DidNotReceive().AddRangeAsync(Arg.Any<IEnumerable<ValueRecord>>());
        await _resultRepository.DidNotReceive().AddOrUpdateAsync(Arg.Any<ResultRecord>(), CancellationToken.None);
    }

    [Fact]
    public async Task ProcessCsvAsync_WithNotValidFile_ShouldSaveAndReturnResult()
    {
        // Arrange
        var data = "Date;ExecutionTime;\n" +
                   "2024-01-15T10:30:15.123Z;\n" +
                   "2024-01-15T10:30:20.456Z;\n" +
                   "2024-01-15T10:30:25.789Z;";
        var formFile = CreateFormFile(data, "test.csv");
        
        // Act
        var (value, result, validationResult) = await _service.ProcessCsvAsync(formFile);
        validationResult.IsValid.Should().BeFalse();
        result.Should().BeNull();
        await _valueRepository.DidNotReceive().DeleteByFileNameAsync("test.csv");
        await _valueRepository.DidNotReceive().AddRangeAsync(Arg.Any<IEnumerable<ValueRecord>>());
        await _resultRepository.DidNotReceive().AddOrUpdateAsync(Arg.Any<ResultRecord>(), CancellationToken.None);
    }

    private static IFormFile CreateValidCsvFile(string filename)
    {
        var data = "Date;ExecutionTime;Value\n" +
                   "2024-01-15T10:30:15.123Z;0.5;42.5\n" +
                   "2024-01-15T10:30:20.456Z;1.2;43.1\n" +
                   "2024-01-15T10:30:25.789Z;0.8;41.9";
        return CreateFormFile(data, filename);
    }
    
    private static IFormFile CreateFormFile(string data, string fileName)
    {
        var file = Substitute.For<IFormFile>();
    
        file.OpenReadStream().Returns(_ =>
        {
            var stream = new MemoryStream();
            var writer = new StreamWriter(stream);
            writer.Write(data);
            writer.Flush();
            stream.Position = 0;
            return stream;
        });
    
        file.FileName.Returns(fileName);
        file.Length.Returns(data.Length);
        file.ContentType.Returns("text/csv");
    
        return file;
    }
}