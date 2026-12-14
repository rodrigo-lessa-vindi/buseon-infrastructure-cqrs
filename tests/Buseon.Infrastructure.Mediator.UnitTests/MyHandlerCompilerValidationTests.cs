using Buseon.Infrastructure.Mediator;

namespace Buseon.Infrastructure.Mediator.UnitTests;

public sealed class MyHandlerCompilerValidationTests
{
    [Fact]
    public void Compile_ThrowsWhenMethodIsNull()
    {
        Assert.Throws<ArgumentNullException>(
            () => MyHandlerCompiler.Compile<Handler, Request, string>(null!));
    }

    [Fact]
    public void Compile_ThrowsForStaticMethod()
    {
        var method = typeof(Handler).GetMethod(nameof(Handler.StaticHandle))!;

        var exception = Assert.Throws<ArgumentException>(
            () => MyHandlerCompiler.Compile<Handler, Request, string>(method));

        Assert.Contains("instance method", exception.Message);
    }

    [Fact]
    public void Compile_ThrowsWhenMethodBelongsToAnotherType()
    {
        var method = typeof(OtherHandler).GetMethod(nameof(OtherHandler.HandleAsync))!;

        Assert.Throws<ArgumentException>(
            () => MyHandlerCompiler.Compile<Handler, Request, string>(method));
    }

    [Theory]
    [InlineData(nameof(Handler.NoParameters))]
    [InlineData(nameof(Handler.WrongRequestType))]
    [InlineData(nameof(Handler.WrongTokenType))]
    public void Compile_ThrowsWhenParametersDoNotMatchRequestAndToken(string methodName)
    {
        var method = typeof(Handler).GetMethod(methodName)!;

        var exception = Assert.Throws<ArgumentException>(
            () => MyHandlerCompiler.Compile<Handler, Request, string>(method));

        Assert.Contains("CancellationToken", exception.Message);
    }

    [Fact]
    public void Compile_ThrowsWhenReturnTypeDoesNotMatchResponse()
    {
        var method = typeof(Handler).GetMethod(nameof(Handler.WrongReturnType))!;

        var exception = Assert.Throws<ArgumentException>(
            () => MyHandlerCompiler.Compile<Handler, Request, string>(method));

        Assert.Contains("Task<String>", exception.Message);
    }

    private sealed record Request;

    private sealed class OtherHandler
    {
        public Task<string> HandleAsync(Request request, CancellationToken ct) => Task.FromResult("");
    }

    private sealed class Handler
    {
        public static Task<string> StaticHandle(Request request, CancellationToken ct) => Task.FromResult("");
        public Task<string> NoParameters() => Task.FromResult("");
        public Task<string> WrongRequestType(string request, CancellationToken ct) => Task.FromResult("");
        public Task<string> WrongTokenType(Request request, int token) => Task.FromResult("");
        public Task<int> WrongReturnType(Request request, CancellationToken ct) => Task.FromResult(0);
    }
}
