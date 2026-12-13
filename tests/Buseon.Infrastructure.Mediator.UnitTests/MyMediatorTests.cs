using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.CQRS.Abstractions.Handlers;
using Buseon.Infrastructure.Mediator;
using Buseon.Infrastructure.Mediator.Registration;
using Microsoft.Extensions.DependencyInjection;

namespace Buseon.Infrastructure.Mediator.UnitTests;

public sealed class MyMediatorTests
{
    [Fact]
    public async Task SendAsync_DispatchesByRuntimeRequestTypeAndReturnsResponse()
    {
        using var provider = CreateServices(services =>
            services.AddMyRequestHandler<SampleRequest, string, SampleRequestHandler>());
        var mediator = provider.GetRequiredService<IMyMediator>();

        var response = await mediator.SendAsync<string>(new SampleRequest("mediator"));

        Assert.Equal("response: mediator", response);
    }

    [Fact]
    public async Task SendAsync_PropagatesHandlerException()
    {
        using var provider = CreateServices(services =>
            services.AddMyRequestHandler<SampleRequest, string, SampleRequestHandler>());
        var mediator = provider.GetRequiredService<IMyMediator>();

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(
            () => mediator.SendAsync<string>(new SampleRequest("failure")));

        Assert.Equal("handler failed", actual.Message);
    }

    [Fact]
    public async Task SendAsync_DispatchesCommandThroughSharedRequestContract()
    {
        using var provider = CreateServices(services =>
            services.AddMyRequestHandler<SampleCommand, Unit, SampleCommandHandler>());
        var mediator = provider.GetRequiredService<IMyMediator>();

        var response = await mediator.SendAsync(new SampleCommand());

        Assert.Equal(Unit.Value, response);
    }

    [Fact]
    public async Task SendAsync_DispatchesQueryAndReturnsItsTypedResult()
    {
        using var provider = CreateServices(services =>
            services.AddMyRequestHandler<SampleQuery, int, SampleQueryHandler>());
        var mediator = provider.GetRequiredService<IMyMediator>();

        var response = await mediator.SendAsync(new SampleQuery());

        Assert.Equal(42, response);
    }

    [Fact]
    public void CommandRequiresMessageMetadataWhileQueryUsesOnlyTheMessageMarker()
    {
        Assert.IsAssignableFrom<IMyMessageMetadata>(new SampleCommand());
        Assert.IsNotAssignableFrom<IMyMessageMetadata>(new SampleQuery());
    }

    [Fact]
    public async Task SendAsync_RunsBehaviorsAroundTheScopedHandler()
    {
        var calls = new List<string>();
        using var provider = CreateServices(services =>
        {
            services.AddMyRequestHandler<SampleRequest, string, SampleRequestHandler>();
            services.AddSingleton(calls);
            services.AddScoped<IMyPipelineBehavior<SampleRequest, string>, RecordingBehavior>();
        });
        var mediator = provider.GetRequiredService<IMyMediator>();

        var result = await mediator.SendAsync(new SampleRequest("pipeline"));

        Assert.Equal("response: pipeline", result);
        Assert.Equal(new[] { "before", "handler", "after" }, calls);
    }

    [Fact]
    public async Task SendAsync_ResolvesAHandlerFromEachRequestScope()
    {
        using var provider = CreateServices(services =>
            services.AddMyRequestHandler<SampleQuery, int, SampleQueryHandler>());
        var firstScope = provider.CreateScope();
        var secondScope = provider.CreateScope();

        var first = await firstScope.ServiceProvider.GetRequiredService<IMyMediator>().SendAsync(new SampleQuery());
        var second = await secondScope.ServiceProvider.GetRequiredService<IMyMediator>().SendAsync(new SampleQuery());

        Assert.Equal(42, first);
        Assert.Equal(42, second);
        Assert.NotSame(
            firstScope.ServiceProvider.GetRequiredService<SampleQueryHandler>(),
            secondScope.ServiceProvider.GetRequiredService<SampleQueryHandler>());
        firstScope.Dispose();
        secondScope.Dispose();
    }

    private static ServiceProvider CreateServices(Action<IServiceCollection> configure)
    {
        var services = new ServiceCollection();
        configure(services);
        services.UseMyMediator();
        return services.BuildServiceProvider();
    }

    private sealed record SampleRequest(string Value) : IMyRequest<string>;

    private sealed class SampleRequestHandler(List<string>? calls = null) : IMyRequestHandler<SampleRequest, string>
    {
        public Task<string> HandleAsync(SampleRequest request, CancellationToken cancellationToken)
        {
            if (request.Value == "failure")
                throw new InvalidOperationException("handler failed");

            calls?.Add("handler");
            return Task.FromResult($"response: {request.Value}");
        }
    }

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

    private sealed class SampleCommandHandler : IMyCommandHandler<SampleCommand>
    {
        public Task<Unit> HandleAsync(SampleCommand command, CancellationToken cancellationToken) =>
            Task.FromResult(Unit.Value);
    }

    private sealed record SampleQuery : IMyQuery<int>;

    private sealed class SampleQueryHandler : IMyQueryHandler<SampleQuery, int>
    {
        public Task<int> HandleAsync(SampleQuery query, CancellationToken cancellationToken) =>
            Task.FromResult(42);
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
}
