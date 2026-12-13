using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.CQRS.Commands;
using Buseon.Infrastructure.WebContext.Abstractions;
using Buseon.Infrastructure.WebContext.RequestsContext;

namespace Buseon.Infrastructure.WebContext.UnitTests;

public sealed class MyRequestContextBehaviorTests
{
    [Fact]
    public async Task HandleAsync_CopiesContextPropertiesToMyCommandBeforeCallingNext()
    {
        var bundle = CreateBundle();
        var behavior = new MyRequestContextBehavior<MyCommand, Unit>(bundle);
        var request = new SampleCommand(new TestClock());
        var nextCalled = false;

        var result = await behavior.HandleAsync(request, () =>
        {
            nextCalled = true;
            AssertContext(request);
            return Task.FromResult(Unit.Value);
        }, CancellationToken.None);

        Assert.True(nextCalled);
        Assert.Equal(Unit.Value, result);
    }

    [Fact]
    public async Task HandleAsync_CopiesContextPropertiesToBaseRequestBeforeCallingNext()
    {
        var bundle = CreateBundle();
        var behavior = new MyRequestContextBehavior<SampleRequest, string>(bundle);
        var request = new SampleRequest();

        var result = await behavior.HandleAsync(request, () =>
        {
            AssertContext(request);
            return Task.FromResult("response");
        }, CancellationToken.None);

        Assert.Equal("response", result);
    }

    private static MyRequestContextBundle CreateBundle() => new()
    {
        ClientApplication = "web-client",
        IpAddress = "192.0.2.10",
        UserEmail = "user@example.com",
        IdempotencyKey = "idem-123",
        CorrelationKey = "corr-456",
        SagaProcessKey = "saga-789"
    };

    private static void AssertContext(IMyRequestContextProperties request)
    {
        Assert.Equal("web-client", request.ClientApplication);
        Assert.Equal("192.0.2.10", request.IpAddress);
        Assert.Equal("user@example.com", request.UserEmail);
        Assert.Equal("idem-123", request.IdempotencyKey);
        Assert.Equal("corr-456", request.CorrelationKey);
        Assert.Equal("saga-789", request.SagaProcessKey);
    }

    private sealed class SampleCommand(IClock clock)
        : MyCommand("aggregate-1", "initial-idem", null, "initial-corr", "initial-saga", "app-1", clock);

    private sealed class TestClock : IClock
    {
        public DateTime UtcNow() => DateTime.UtcNow;
    }

    private sealed class SampleRequest : MyBaseRequest<string> { }
}
