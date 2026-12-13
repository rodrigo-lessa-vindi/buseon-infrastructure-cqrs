using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.Mediator;
using Buseon.Infrastructure.Mediator.Registration;
using Microsoft.Extensions.DependencyInjection;

namespace Buseon.Infrastructure.Mediator.UnitTests;

public sealed class MyRequestDispatcherTests
{
    [Fact]
    public async Task DispatchAsync_PassesRequestAndCancellationTokenToScopedHandler()
    {
        var request = new SampleRequest("hello");
        using var cancellation = new CancellationTokenSource();
        var handler = new RecordingHandler();
        var registry = CreateRegistry();
        using var provider = new ServiceCollection().AddSingleton(handler).BuildServiceProvider();
        var dispatcher = new MyRequestDispatcher<SampleRequest, string>([], registry, provider);

        var response = await dispatcher.DispatchAsync(request, cancellation.Token);

        Assert.Equal("handled: hello", response);
        Assert.Same(request, handler.Request);
        Assert.Equal(cancellation.Token, handler.CancellationToken);
    }

    [Fact]
    public async Task DispatchAsync_ExecutesBehaviorsInRegistrationOrder()
    {
        var calls = new List<string>();
        var registry = CreateRegistry(calls);
        using var provider = new ServiceCollection().AddSingleton(new RecordingHandler(calls)).BuildServiceProvider();
        var dispatcher = new MyRequestDispatcher<SampleRequest, string>(
            [new RecordingBehavior("first", calls), new RecordingBehavior("second", calls)], registry, provider);

        var response = await dispatcher.DispatchAsync(new SampleRequest("pipeline"), CancellationToken.None);

        Assert.Equal("handled: pipeline", response);
        Assert.Equal(new[] { "first:before", "second:before", "handler", "second:after", "first:after" }, calls);
    }

    [Fact]
    public async Task DispatchAsync_PropagatesHandlerException()
    {
        var exception = new InvalidOperationException("handler failed");
        var registry = CreateRegistry(exception: exception);
        using var provider = new ServiceCollection().AddSingleton(new RecordingHandler()).BuildServiceProvider();
        var dispatcher = new MyRequestDispatcher<SampleRequest, string>([], registry, provider);

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(
            () => dispatcher.DispatchAsync(new SampleRequest("failure"), CancellationToken.None));

        Assert.Same(exception, actual);
    }

    private static MyHandlerRegistry CreateRegistry(List<string>? calls = null, Exception? exception = null)
    {
        var method = typeof(RecordingHandler).GetMethod(nameof(RecordingHandler.HandleAsync))!;
        var invoker = MyHandlerCompiler.Compile(typeof(RecordingHandler), method, typeof(SampleRequest));
        return new MyHandlerRegistry(
        [
            new MyHandlerRegistration(typeof(SampleRequest), typeof(RecordingHandler), async (handler, request, token) =>
            {
                if (exception is not null)
                    return await Task.FromException<object?>(exception);
                return await invoker(handler, request, token);
            })
        ]);
    }

    private sealed record SampleRequest(string Value) : IMyRequest<string>;

    private sealed class RecordingHandler(List<string>? calls = null)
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
