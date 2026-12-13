using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.Mediator;
using Buseon.Infrastructure.Mediator.Registration;

namespace Buseon.Infrastructure.Mediator.UnitTests;

public sealed class MyRequestDispatcherTests
{
    [Fact]
    public async Task DispatchAsync_PassesRequestAndCancellationTokenToHandler()
    {
        var request = new SampleRequest("hello");
        using var cancellation = new CancellationTokenSource();
        var handler = new RecordingHandler();
        var dispatcher = new MyRequestDispatcher<SampleRequest, string>([], handler);

        var response = await dispatcher.DispatchAsync(request, cancellation.Token);

        Assert.Equal("handled: hello", response);
        Assert.Same(request, handler.Request);
        Assert.Equal(cancellation.Token, handler.CancellationToken);
    }

    [Fact]
    public async Task DispatchAsync_ExecutesBehaviorsInRegistrationOrder()
    {
        var calls = new List<string>();
        var dispatcher = new MyRequestDispatcher<SampleRequest, string>(
            [new RecordingBehavior("first", calls), new RecordingBehavior("second", calls)],
            new RecordingHandler(calls));

        var response = await dispatcher.DispatchAsync(new SampleRequest("pipeline"), CancellationToken.None);

        Assert.Equal("handled: pipeline", response);
        Assert.Equal(new[] { "first:before", "second:before", "handler", "second:after", "first:after" }, calls);
    }

    [Fact]
    public async Task DispatchAsync_PropagatesHandlerException()
    {
        var exception = new InvalidOperationException("handler failed");
        var dispatcher = new MyRequestDispatcher<SampleRequest, string>([], new ThrowingHandler(exception));

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(
            () => dispatcher.DispatchAsync(new SampleRequest("failure"), CancellationToken.None));

        Assert.Same(exception, actual);
    }

    private sealed record SampleRequest(string Value) : IMyRequest<string>;

    private sealed class RecordingHandler(List<string>? calls = null) : IMyRequestHandler<SampleRequest, string>
    {
        public SampleRequest? Request { get; private set; }
        public CancellationToken CancellationToken { get; private set; }

        public Task<string> HandleAsync(SampleRequest request, CancellationToken cancellationToken)
        {
            Request = request;
            CancellationToken = cancellationToken;
            calls?.Add("handler");
            return Task.FromResult($"handled: {request.Value}");
        }
    }

    private sealed class ThrowingHandler(Exception exception) : IMyRequestHandler<SampleRequest, string>
    {
        public Task<string> HandleAsync(SampleRequest request, CancellationToken cancellationToken) =>
            Task.FromException<string>(exception);
    }

    private sealed class RecordingBehavior(string name, List<string> calls) : IMyPipelineBehavior<SampleRequest, string>
    {
        public async Task<string> HandleAsync(
            SampleRequest request,
            MyRequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            calls.Add($"{name}:before");
            var response = await next();
            calls.Add($"{name}:after");
            return response;
        }
    }
}

public sealed class MyHandlerCompilerTests
{
    [Fact]
    public async Task Compile_CreatesDelegateThatInvokesHandlerWithRequestAndToken()
    {
        var request = new SampleRequest("compiled");
        using var cancellation = new CancellationTokenSource();
        var handler = new SampleHandler();
        var method = typeof(SampleHandler).GetMethod(nameof(SampleHandler.HandleAsync))!;
        CompiledRequestHandlerDelegate compiled = MyHandlerCompiler.Compile(handler, method, typeof(SampleRequest));

        var response = await compiled(request, cancellation.Token);

        Assert.Equal("compiled: compiled", response);
        Assert.Same(request, handler.Request);
        Assert.Equal(cancellation.Token, handler.CancellationToken);
    }

    [Fact]
    public async Task Compile_PropagatesHandlerException()
    {
        var handler = new SampleHandler(new InvalidOperationException("compiled handler failed"));
        var method = typeof(SampleHandler).GetMethod(nameof(SampleHandler.HandleAsync))!;
        var compiled = MyHandlerCompiler.Compile(handler, method, typeof(SampleRequest));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => compiled(new SampleRequest("failure"), CancellationToken.None));
    }

    private sealed record SampleRequest(string Value);

    private sealed class SampleHandler(Exception? exception = null)
    {
        public SampleRequest? Request { get; private set; }
        public CancellationToken CancellationToken { get; private set; }

        public Task<object> HandleAsync(SampleRequest request, CancellationToken cancellationToken)
        {
            Request = request;
            CancellationToken = cancellationToken;
            return exception is null
                ? Task.FromResult<object>($"compiled: {request.Value}")
                : Task.FromException<object>(exception);
        }
    }
}

public sealed class MyHandlerRegistryTests
{
    [Fact]
    public async Task RegisterAndGet_ReturnsDelegateForRequestType()
    {
        var registry = new MyHandlerRegistry();
        CompiledRequestHandlerDelegate handler = (request, _) => Task.FromResult<object?>(request);
        registry.Register(typeof(SampleRequest), handler);
        var request = new SampleRequest();

        var registered = registry.Get(typeof(SampleRequest));

        Assert.Same(handler, registered);
        Assert.Same(request, await registered(request, CancellationToken.None));
    }

    [Fact]
    public void Get_ThrowsWhenRequestTypeIsNotRegistered()
    {
        var registry = new MyHandlerRegistry();

        Assert.Throws<KeyNotFoundException>(() => registry.Get(typeof(SampleRequest)));
    }

    private sealed class SampleRequest { }
}

public sealed class MyMediatorTests
{
    [Fact]
    public async Task SendAsync_DispatchesByRuntimeRequestTypeAndReturnsResponse()
    {
        var request = new SampleRequest("mediator");
        var registry = new MyHandlerRegistry();
        registry.Register(typeof(SampleRequest), (received, _) =>
            Task.FromResult<object?>($"response: {((SampleRequest)received).Value}"));
        var mediator = new MyMediator(registry);

        var response = await mediator.SendAsync<string>(request);

        Assert.Equal("response: mediator", response);
    }

    [Fact]
    public async Task SendAsync_PropagatesHandlerException()
    {
        var exception = new InvalidOperationException("mediator handler failed");
        var registry = new MyHandlerRegistry();
        registry.Register(typeof(SampleRequest), (_, _) => Task.FromException<object?>(exception));
        var mediator = new MyMediator(registry);

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(
            () => mediator.SendAsync<string>(new SampleRequest("failure")));

        Assert.Same(exception, actual);
    }

    private sealed record SampleRequest(string Value) : IMyRequest<string>;
}
