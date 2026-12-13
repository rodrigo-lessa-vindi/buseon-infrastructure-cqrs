using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.Mediator;
using Buseon.Infrastructure.Mediator.Registration;
using Buseon.Infrastructure.Mediator.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Buseon.Infrastructure.Mediator.UnitTests;

public sealed class MyMediatorTests
{
    [Fact]
    public async Task SendAsync_DispatchesByRuntimeRequestTypeAndReturnsResponse()
    {
        var request = new SampleRequest("mediator");
        var registry = new MyHandlerRegistry();
        registry.Register(typeof(SampleRequest), (received, _) =>
            Task.FromResult<object?>($"response: {((SampleRequest)received).Value}"));
        using var provider = CreateProvider(registry);
        var mediator = provider.GetRequiredService<IMyMediator>();

        var response = await mediator.SendAsync<string>(request);

        Assert.Equal("response: mediator", response);
    }

    [Fact]
    public async Task SendAsync_PropagatesHandlerException()
    {
        var exception = new InvalidOperationException("mediator handler failed");
        var registry = new MyHandlerRegistry();
        registry.Register(typeof(SampleRequest), (_, _) => Task.FromException<object?>(exception));
        using var provider = CreateProvider(registry);
        var mediator = provider.GetRequiredService<IMyMediator>();

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(
            () => mediator.SendAsync<string>(new SampleRequest("failure")));

        Assert.Same(exception, actual);
    }

    [Fact]
    public async Task SendAsync_DispatchesCommandThroughSharedRequestContract()
    {
        var command = new SampleCommand();
        var registry = new MyHandlerRegistry();
        registry.Register(typeof(SampleCommand), (received, _) =>
        {
            Assert.Same(command, received);
            return Task.FromResult<object?>(Unit.Value);
        });
        using var provider = CreateProvider(registry);
        var mediator = provider.GetRequiredService<IMyMediator>();

        var response = await mediator.SendAsync(command);

        Assert.Equal(Unit.Value, response);
    }

    [Fact]
    public async Task SendAsync_DispatchesQueryAndReturnsItsTypedResult()
    {
        var query = new SampleQuery();
        var registry = new MyHandlerRegistry();
        registry.Register(typeof(SampleQuery), (received, _) =>
        {
            Assert.Same(query, received);
            return Task.FromResult<object?>(42);
        });
        using var provider = CreateProvider(registry);
        var mediator = provider.GetRequiredService<IMyMediator>();

        var response = await mediator.SendAsync(query);

        Assert.Equal(42, response);
    }

    [Fact]
    public void CommandRequiresMessageMetadataWhileQueryUsesOnlyTheMessageMarker()
    {
        Assert.IsAssignableFrom<IMyMessageMetadata>(new SampleCommand());
        Assert.IsNotAssignableFrom<IMyMessageMetadata>(new SampleQuery());
    }

    [Fact]
    public async Task SendAsync_RunsBehaviorsAroundTheCompiledHandler()
    {
        var calls = new List<string>();
        var registry = new MyHandlerRegistry();
        registry.Register(typeof(SampleRequest), (received, _) =>
        {
            calls.Add("handler");
            return Task.FromResult<object?>($"response: {((SampleRequest)received).Value}");
        });
        using var provider = CreateProvider(registry, calls);
        var mediator = provider.GetRequiredService<IMyMediator>();

        var result = await mediator.SendAsync(new SampleRequest("pipeline"));

        Assert.Equal("response: pipeline", result);
        Assert.Equal(new[] { "before", "handler", "after" }, calls);
    }

    private static ServiceProvider CreateProvider(MyHandlerRegistry registry, List<string>? calls = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton(registry);
        services.UseMyMediator();
        if (calls is not null)
            services.AddScoped<IMyPipelineBehavior<SampleRequest, string>>(_ => new RecordingBehavior(calls));
        return services.BuildServiceProvider();
    }

    private sealed class RecordingBehavior(List<string> calls) : IMyPipelineBehavior<SampleRequest, string>
    {
        public async Task<string> HandleAsync(
            SampleRequest request,
            MyRequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            calls.Add("before");
            var response = await next();
            calls.Add("after");
            return response;
        }
    }

    private sealed record SampleRequest(string Value) : IMyRequest<string>;

    private sealed class SampleCommand : IMyCommand
    {
        public string MessageId { get; set; } = "message-id";
        public string AggregateId { get; set; } = "aggregate-id";
        public string ApplicationId { get; set; } = "application-id";
        public string IdempotencyKey { get; set; } = "idempotency-key";
        public string? SessionKey { get; set; }
        public string? CorrelationKey { get; set; }
        public string? SagaProcessKey { get; set; }
        public string? UserEmail { get; set; }
        public DateTime OccurredAt { get; set; }
    }

    private sealed record SampleQuery : IMyQuery<int>;
}
