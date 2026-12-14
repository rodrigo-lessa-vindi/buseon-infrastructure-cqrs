using Buseon.Infrastructure.WebContext.Abstractions;
using Buseon.Infrastructure.WebContext.RequestsContext;

namespace Buseon.Infrastructure.WebContext.UnitTests;

public sealed class MyRequestContextBundleTests
{
    [Fact]
    public void Properties_AreNullByDefault()
    {
        IMyRequestContextBundle bundle = new MyRequestContextBundle();

        Assert.Null(bundle.ClientApplication);
        Assert.Null(bundle.IpAddress);
        Assert.Null(bundle.UserEmail);
        Assert.Null(bundle.IdempotencyKey);
        Assert.Null(bundle.CorrelationKey);
        Assert.Null(bundle.SagaProcessKey);
    }
}
