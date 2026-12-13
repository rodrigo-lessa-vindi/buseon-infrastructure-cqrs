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
        var registry = new MyHandlerRegistry();
        SampleRequest? receivedRequest = null;
        CancellationToken receivedToken = default;
        registry.Register(typeof(SampleRequest), (received, token) =>
        {
            receivedRequest = (SampleRequest)received;
            receivedToken = token;
            return Task.FromResult<object?>($"handled: {receivedRequest.Value}");
        });
        var dispatcher = new MyRequestDispatcher<SampleRequest, string>([], registry);

        var response = await dispatcher.DispatchAsync(request, cancellation.Token);

        Assert.Equal("handled: hello", response);
        Assert.Same(request, receivedRequest);
        Assert.Equal(cancellation.Token, receivedToken);
    }

    [Fact]
    public async Task DispatchAsync_ExecutesBehaviorsInRegistrationOrder()
    {
        var calls = new List<string>();
        var registry = new MyHandlerRegistry();
        registry.Register(typeof(SampleRequest), (request, _) =>
        {
            calls.Add("handler");
            return Task.FromResult<object?>($"handled: {((SampleRequest)request).Value}");
        });
        var dispatcher = new MyRequestDispatcher<SampleRequest, string>(
            [new RecordingBehavior("first", calls), new RecordingBehavior("second", calls)], registry);

        var response = await dispatcher.DispatchAsync(new SampleRequest("pipeline"), CancellationToken.None);

        Assert.Equal("handled: pipeline", response);
        Assert.Equal(new[] { "first:before", "second:before", "handler", "second:after", "first:after" }, calls);
    }

    [Fact]
    public async Task DispatchAsync_PropagatesHandlerException()
    {
        var exception = new InvalidOperationException("handler failed");
        var registry = new MyHandlerRegistry();
        registry.Register(typeof(SampleRequest), (_, _) => Task.FromException<object?>(exception));
        var dispatcher = new MyRequestDispatcher<SampleRequest, string>([], registry);

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(
            () => dispatcher.DispatchAsync(new SampleRequest("failure"), CancellationToken.None));

        Assert.Same(exception, actual);
    }

    private sealed record SampleRequest(string Value) : IMyRequest<string>;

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
