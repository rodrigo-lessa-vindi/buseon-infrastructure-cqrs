using Buseon.Infrastructure.Mediator.Abstractions;
using Buseon.Infrastructure.Mediator.Registration;

namespace Buseon.Infrastructure.Mediator.UnitTests;

public sealed class MyHandlerRegistryTests
{
    [Fact]
    public void Get_ReturnsCachedRouteForRequestType()
    {
        var route = new TestRoute();
        var registry = new MyHandlerRegistry(
        [
            new MyHandlerRegistration(typeof(SampleRequest), route)
        ]);

        Assert.Same(route, registry.Get(typeof(SampleRequest)));
    }

    [Fact]
    public void Get_ThrowsWhenRequestTypeIsNotRegistered()
    {
        var registry = new MyHandlerRegistry([]);

        Assert.Throws<InvalidOperationException>(() => registry.Get(typeof(SampleRequest)));
    }

    private sealed class SampleRequest { }

    private sealed class TestRoute : IMyRequestDispatcher
    {
        public Task<object?> DispatchAsync(IServiceProvider serviceProvider, object request, CancellationToken cancellationToken) =>
            Task.FromResult<object?>(request);
    }
}
