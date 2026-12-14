using Buseon.Infrastructure.Exceptions;
using FluentValidation;
using FluentValidation.Results;

namespace Buseon.Infrastructure.UnitTests;

public sealed class ExceptionsTests
{
    private static readonly ValidationFailure[] Failures =
    [
        new("Name", "Name is required"),
        new("Age", "Age must be positive")
    ];

    [Fact]
    public void ConfigurationErrorException_KeepsMessage()
    {
        var exception = new ConfigurationErrorException("missing setting");

        Assert.Equal("missing setting", exception.Message);
    }

    [Fact]
    public void FrustratedCommandExecutionException_UsesDefaultMessage()
    {
        var exception = new FrustratedCommandExecutionException(Failures);

        Assert.Equal("Frustrated command execution", exception.Message);
    }

    [Fact]
    public void FrustratedQueryExecutionException_WithErrors_UsesDefaultMessageAndKeepsErrors()
    {
        var exception = new FrustratedQueryExecutionException(Failures);

        Assert.StartsWith("Frustrated query execution", exception.Message);
        Assert.Equal(Failures, exception.Errors);
    }

    [Fact]
    public void FrustratedQueryExecutionException_WithMessage_KeepsMessage()
    {
        var exception = new FrustratedQueryExecutionException("custom");

        Assert.Equal("custom", exception.Message);
    }

    [Fact]
    public void FrustratedQueryExecutionException_WithMessageAndErrors_KeepsErrors()
    {
        var exception = new FrustratedQueryExecutionException("custom", Failures);

        Assert.StartsWith("custom", exception.Message);
        Assert.Equal(Failures, exception.Errors);
    }

    [Fact]
    public void FrustratedQueryExecutionException_AppendingDefaultMessage_IncludesFailureText()
    {
        var exception = new FrustratedQueryExecutionException("custom", Failures, appendDefaultMessage: true);

        Assert.Contains("Name is required", exception.Message);
        Assert.Contains("Age must be positive", exception.Message);
    }

    [Fact]
    public void FrustratedQueryExecutionException_IsAValidationException()
    {
        Assert.IsAssignableFrom<ValidationException>(new FrustratedQueryExecutionException(Failures));
    }
}
