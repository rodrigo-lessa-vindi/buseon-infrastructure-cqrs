using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.Mediator;
using Buseon.Infrastructure.Mediator.Registration;

namespace Buseon.Infrastructure.Mediator.UnitTests;

public sealed class MyHandlerCompilerTests
{
    [Fact]
    public async Task Compile_CreatesDelegateThatInvokesHandlerWithRequestAndToken()
    {
        var request = new SampleRequest("compiled");
        using var cancellation = new CancellationTokenSource();
        var handler = new SampleHandler();
        var method = typeof(SampleHandler).GetMethod(nameof(SampleHandler.HandleAsync))!;
        CompiledRequestHandlerDelegate compiled = MyHandlerCompiler.Compile(typeof(SampleHandler), method, typeof(SampleRequest));

        var response = await compiled(handler, request, cancellation.Token);

        Assert.Equal("compiled: compiled", response);
        Assert.Same(request, handler.Request);
        Assert.Equal(cancellation.Token, handler.CancellationToken);
    }

    [Fact]
    public async Task Compile_PropagatesHandlerException()
    {
        var handler = new SampleHandler(new InvalidOperationException("compiled handler failed"));
        var method = typeof(SampleHandler).GetMethod(nameof(SampleHandler.HandleAsync))!;
        var compiled = MyHandlerCompiler.Compile(typeof(SampleHandler), method, typeof(SampleRequest));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => compiled(handler, new SampleRequest("failure"), CancellationToken.None));
    }

    private sealed record SampleRequest(string Value);

    private sealed class SampleHandler(Exception? exception = null)
    {
        public SampleRequest? Request { get; private set; }
        public CancellationToken CancellationToken { get; private set; }

        public Task<string> HandleAsync(SampleRequest request, CancellationToken cancellationToken)
        {
            Request = request;
            CancellationToken = cancellationToken;
            return exception is null
                ? Task.FromResult($"compiled: {request.Value}")
                : Task.FromException<string>(exception);
        }
    }
}
