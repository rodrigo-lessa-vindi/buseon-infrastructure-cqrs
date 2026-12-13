using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Buseon.Infrastructure.Mediator.UnitTests;

public sealed class MyRequestDispatcherTests
{
    [Fact]
    public async Task DispatchAsync_PassesRequestAndCancellationTokenToScopedHandler()
    {
        var request = new SampleRequest("hello");
        using var cancellation = new CancellationTokenSource();
        using var provider = CreateProvider();
        var dispatcher = CreateDispatcher();

        var response = await dispatcher.DispatchAsync(provider, request, cancellation.Token);

        Assert.Equal("handled: hello", response);
        var handler = provider.GetRequiredService<RecordingHandler>();
        Assert.Same(request, handler.Request);
        Assert.Equal(cancellation.Token, handler.CancellationToken);
    }

    [Fact]
    public async Task DispatchAsync_ExecutesBehaviorsInRegistrationOrder()
    {
        var calls = new List<string>();
        using var provider = CreateProvider(calls);
        var dispatcher = CreateDispatcher();

        var result = await dispatcher.DispatchAsync(provider, new SampleRequest("pipeline"), CancellationToken.None);

        Assert.Equal("handled: pipeline", result);
        Assert.Equal(new[] { "first:before", "second:before", "handler", "second:after", "first:after" }, calls);
    }

    [Fact]
    public async Task DispatchAsync_PassesCancellationTokenToBehaviors()
    {
        using var cancellation = new CancellationTokenSource();
        var receivedTokens = new List<CancellationToken>();
        using var provider = CreateProviderWithBehavior(
            services => services.AddScoped<IMyPipelineBehavior<SampleRequest, string>>(
                _ => new CancellationTokenRecordingBehavior(receivedTokens)));
        var dispatcher = CreateDispatcher();

        var response = await dispatcher.DispatchAsync(
            provider,
            new SampleRequest("token"),
            cancellation.Token);

        Assert.Equal("handled: token", response);
        Assert.Equal(new[] { cancellation.Token }, receivedTokens);
    }

    [Fact]
    public async Task DispatchAsync_AllowsBehaviorToShortCircuitHandler()
    {
        var calls = new List<string>();
        using var provider = CreateProviderWithBehavior(services =>
        {
            services.AddSingleton(calls);
            services.AddScoped<IMyPipelineBehavior<SampleRequest, string>, ShortCircuitBehavior>();
            services.AddScoped<RecordingHandler>(_ => new RecordingHandler(calls));
        });
        var dispatcher = CreateDispatcher();

        var response = await dispatcher.DispatchAsync(
            provider,
            new SampleRequest("short-circuit"),
            CancellationToken.None);

        Assert.Equal("short-circuited", response);
        Assert.Empty(calls);
    }

    [Fact]
    public async Task DispatchAsync_PropagatesHandlerException()
    {
        using var provider = CreateProvider();
        var dispatcher = CreateDispatcher();

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(
            () => dispatcher.DispatchAsync(provider, new SampleRequest("failure"), CancellationToken.None));

        Assert.Equal("handler failed", actual.Message);
    }

    private static ServiceProvider CreateProvider(List<string>? calls = null)
    {
        var services = new ServiceCollection();
        services.AddScoped<RecordingHandler>();
        if (calls is not null)
        {
            services.AddSingleton(calls);
            services.AddScoped<IMyPipelineBehavior<SampleRequest, string>>(_ => new RecordingBehavior("first", calls));
            services.AddScoped<IMyPipelineBehavior<SampleRequest, string>>(_ => new RecordingBehavior("second", calls));
        }
        return services.BuildServiceProvider();
    }

    private static ServiceProvider CreateProviderWithBehavior(Action<IServiceCollection> configure)
    {
        var services = new ServiceCollection();
        services.AddScoped<RecordingHandler>();
        configure(services);
        return services.BuildServiceProvider();
    }

    private static MyRequestDispatcher<SampleRequest, string, RecordingHandler> CreateDispatcher()
    {
        var method = typeof(RecordingHandler).GetMethod(nameof(RecordingHandler.HandleAsync))!;
        return new MyRequestDispatcher<SampleRequest, string, RecordingHandler>(
            MyHandlerCompiler.Compile<RecordingHandler, SampleRequest, string>(method));
    }

    private sealed record SampleRequest(string Value) : IMyRequest<string>;

    private sealed class RecordingHandler(List<string>? calls = null)
        : IMyRequestHandler<SampleRequest, string>
    {
        public SampleRequest? Request { get; private set; }
        public CancellationToken CancellationToken { get; private set; }

        public Task<string> HandleAsync(SampleRequest request, CancellationToken cancellationToken)
        {
            if (request.Value == "failure")
                throw new InvalidOperationException("handler failed");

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

    private sealed class CancellationTokenRecordingBehavior(List<CancellationToken> receivedTokens)
        : IMyPipelineBehavior<SampleRequest, string>
    {
        public Task<string> HandleAsync(
            SampleRequest request,
            MyRequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            receivedTokens.Add(cancellationToken);
            return next();
        }
    }

    private sealed class ShortCircuitBehavior : IMyPipelineBehavior<SampleRequest, string>
    {
        public Task<string> HandleAsync(
            SampleRequest request,
            MyRequestHandlerDelegate<string> next,
            CancellationToken cancellationToken) =>
            Task.FromResult("short-circuited");
    }
}
