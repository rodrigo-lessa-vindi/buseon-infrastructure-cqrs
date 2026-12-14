using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.WebContext.Abstractions;
using Buseon.Infrastructure.WebContext.Registration;
using Buseon.Infrastructure.WebContext.RequestsContext;
using Microsoft.Extensions.DependencyInjection;

namespace Buseon.Infrastructure.WebContext.UnitTests;

public sealed class RequestContextCollectionExtensionsTests
{
    [Fact]
    public void EnrichRequestContext_RegistersTheSameBundleInstancePerScope()
    {
        var services = new ServiceCollection();
        services.EnrichRequestContext();
        using var provider = services.BuildServiceProvider();

        using var scope = provider.CreateScope();
        var concrete = scope.ServiceProvider.GetRequiredService<MyRequestContextBundle>();
        var abstraction = scope.ServiceProvider.GetRequiredService<IMyRequestContextBundle>();

        Assert.Same(concrete, abstraction);
    }

    [Fact]
    public void EnrichRequestContext_CreatesANewBundleForEachScope()
    {
        var services = new ServiceCollection();
        services.EnrichRequestContext();
        using var provider = services.BuildServiceProvider();

        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        Assert.NotSame(
            first.ServiceProvider.GetRequiredService<IMyRequestContextBundle>(),
            second.ServiceProvider.GetRequiredService<IMyRequestContextBundle>());
    }

    [Fact]
    public void EnrichRequestContext_RegistersTheContextBehaviorAsAPipelineBehavior()
    {
        var services = new ServiceCollection();
        services.EnrichRequestContext();
        using var provider = services.BuildServiceProvider();

        using var scope = provider.CreateScope();
        var behaviors = scope.ServiceProvider.GetServices<IMyPipelineBehavior<SampleRequest, string>>();

        Assert.IsType<MyRequestContextBehavior<SampleRequest, string>>(Assert.Single(behaviors));
    }

    private sealed class SampleRequest : MyBaseRequest<string>;
}
