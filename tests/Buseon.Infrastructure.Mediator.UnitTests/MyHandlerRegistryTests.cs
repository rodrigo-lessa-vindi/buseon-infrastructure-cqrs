using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.Mediator;
using Buseon.Infrastructure.Mediator.Registration;

namespace Buseon.Infrastructure.Mediator.UnitTests;

public sealed class MyHandlerRegistryTests
{
    [Fact]
    public async Task RegisterAndGet_ReturnsDelegateForRequestType()
    {
        var registry = new MyHandlerRegistry();
        CompiledRequestHandlerDelegate handler = (_, request, _) => Task.FromResult<object?>(request);
        var registration = new MyHandlerRegistration(typeof(SampleRequest), typeof(object), handler);
        registry.Register(registration);
        var request = new SampleRequest();

        var registered = registry.Get(typeof(SampleRequest));

        Assert.Same(registration, registered);
        Assert.Same(request, await registered.Invoke(new object(), request, CancellationToken.None));
    }

    [Fact]
    public void Get_ThrowsWhenRequestTypeIsNotRegistered()
    {
        var registry = new MyHandlerRegistry();

        Assert.Throws<KeyNotFoundException>(() => registry.Get(typeof(SampleRequest)));
    }

    private sealed class SampleRequest { }
}
