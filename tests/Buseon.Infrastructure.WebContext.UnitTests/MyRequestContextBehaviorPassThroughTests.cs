using Buseon.Infrastructure.WebContext.RequestsContext;

namespace Buseon.Infrastructure.WebContext.UnitTests;

public sealed class MyRequestContextBehaviorPassThroughTests
{
    [Fact]
    public async Task HandleAsync_CallsNextForRequestsWithoutContextProperties()
    {
        var behavior = new MyRequestContextBehavior<PlainRequest, string>(
            new MyRequestContextBundle { ClientApplication = "web" });

        var result = await behavior.HandleAsync(new PlainRequest(), () => Task.FromResult("done"), CancellationToken.None);

        Assert.Equal("done", result);
    }

    [Fact]
    public async Task HandleAsync_OverwritesRequestValuesWithBundleValues()
    {
        var behavior = new MyRequestContextBehavior<ContextRequest, string>(new MyRequestContextBundle());
        var request = new ContextRequest { ClientApplication = "stale", IdempotencyKey = "stale" };

        await behavior.HandleAsync(request, () => Task.FromResult("done"), CancellationToken.None);

        Assert.Null(request.ClientApplication);
        Assert.Null(request.IdempotencyKey);
    }

    private sealed class PlainRequest;

    private sealed class ContextRequest : Buseon.Infrastructure.Abstractions.MyBaseRequest<string>;
}
