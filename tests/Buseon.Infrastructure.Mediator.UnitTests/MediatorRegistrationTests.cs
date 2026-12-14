using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.Mediator.Registration;
using Microsoft.Extensions.DependencyInjection;

namespace Buseon.Infrastructure.Mediator.UnitTests;

public sealed class MediatorRegistrationTests
{
    [Fact]
    public void AddMyRequestHandler_RegistersHandlerAsScopedAndReturnsTheCollection()
    {
        var services = new ServiceCollection();

        var returned = services.AddMyRequestHandler<Ping, string, PingHandler>();

        Assert.Same(services, returned);
        var descriptor = Assert.Single(services, d => d.ServiceType == typeof(PingHandler));
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
    }

    [Fact]
    public void AddMyRequestHandler_DoesNotReplaceAnExistingHandlerRegistration()
    {
        var services = new ServiceCollection();
        services.AddSingleton<PingHandler>();

        services.AddMyRequestHandler<Ping, string, PingHandler>();

        var descriptor = Assert.Single(services, d => d.ServiceType == typeof(PingHandler));
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void AddMyRequestHandler_ThrowsWhenHandleAsyncIsNotPublic()
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<InvalidOperationException>(
            () => services.AddMyRequestHandler<Ping, string, ExplicitHandler>());

        Assert.Contains("HandleAsync", exception.Message);
    }

    [Fact]
    public void UseMyMediator_CanBeCalledTwiceWithoutDuplicatingRegistrations()
    {
        var services = new ServiceCollection();

        services.UseMyMediator();
        services.UseMyMediator();

        Assert.Single(services, d => d.ServiceType == typeof(MyHandlerRegistry));
        Assert.Single(services, d => d.ServiceType == typeof(MyMediator));
        Assert.Single(services, d => d.ServiceType == typeof(IMyMediator));
    }

    [Fact]
    public async Task UseMyMediator_ResolvesTheSameMediatorForConcreteAndAbstraction()
    {
        var services = new ServiceCollection();
        services.AddMyRequestHandler<Ping, string, PingHandler>();
        services.UseMyMediator();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var concrete = scope.ServiceProvider.GetRequiredService<MyMediator>();
        var abstraction = scope.ServiceProvider.GetRequiredService<IMyMediator>();

        Assert.Same(concrete, abstraction);
        Assert.Equal("pong", await abstraction.SendAsync(new Ping()));
    }

    [Fact]
    public async Task SendAsync_ThrowsWhenNoHandlerIsRegisteredForTheRequest()
    {
        var services = new ServiceCollection();
        services.UseMyMediator();
        using var provider = services.BuildServiceProvider();
        var mediator = provider.GetRequiredService<IMyMediator>();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => mediator.SendAsync(new Ping()));

        Assert.Contains(nameof(Ping), exception.Message);
    }

    [Fact]
    public async Task SendAsync_ThrowsWhenRequestIsNull()
    {
        var services = new ServiceCollection();
        services.UseMyMediator();
        using var provider = services.BuildServiceProvider();
        var mediator = provider.GetRequiredService<IMyMediator>();

        await Assert.ThrowsAsync<ArgumentNullException>(() => mediator.SendAsync<string>(null!));
    }

    [Fact]
    public void Registry_ThrowsWhenTheSameRequestTypeIsRegisteredTwice()
    {
        var dispatcher = new NoopDispatcher();

        Assert.Throws<ArgumentException>(() => new MyHandlerRegistry(
        [
            new MyHandlerRegistration(typeof(Ping), dispatcher),
            new MyHandlerRegistration(typeof(Ping), dispatcher)
        ]));
    }

    [Fact]
    public void Registry_ErrorMessageNamesTheMissingRequestType()
    {
        var registry = new MyHandlerRegistry([]);

        var exception = Assert.Throws<InvalidOperationException>(() => registry.Get(typeof(Ping)));

        Assert.Contains(typeof(Ping).FullName!, exception.Message);
    }

    private sealed record Ping : IMyRequest<string>;

    private sealed class PingHandler : IMyRequestHandler<Ping, string>
    {
        public Task<string> HandleAsync(Ping request, CancellationToken cancellationToken) => Task.FromResult("pong");
    }

    private sealed class ExplicitHandler : IMyRequestHandler<Ping, string>
    {
        Task<string> IMyRequestHandler<Ping, string>.HandleAsync(Ping request, CancellationToken cancellationToken) =>
            Task.FromResult("pong");
    }

    private sealed class NoopDispatcher : Buseon.Infrastructure.Mediator.Abstractions.IMyRequestDispatcher
    {
        public Task<object?> DispatchAsync(IServiceProvider serviceProvider, object request, CancellationToken cancellationToken) =>
            Task.FromResult<object?>(null);
    }
}
