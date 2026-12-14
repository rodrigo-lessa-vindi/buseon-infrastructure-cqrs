using Buseon.Infrastructure.Abstractions;

namespace Buseon.Infrastructure.UnitTests;

public sealed class MyBaseRequestTests
{
    [Fact]
    public void ContextProperties_AreNullByDefault()
    {
        var request = new SampleRequest();

        Assert.Null(request.ClientApplication);
        Assert.Null(request.IpAddress);
        Assert.Null(request.UserEmail);
        Assert.Null(request.IdempotencyKey);
        Assert.Null(request.CorrelationKey);
        Assert.Null(request.SagaProcessKey);
    }

    [Fact]
    public void ContextProperties_StoreAssignedValues()
    {
        IMyRequestContextProperties request = new SampleRequest
        {
            ClientApplication = "app",
            IpAddress = "192.0.2.1",
            UserEmail = "user@example.com",
            IdempotencyKey = "idem",
            CorrelationKey = "corr",
            SagaProcessKey = "saga"
        };

        Assert.Equal("app", request.ClientApplication);
        Assert.Equal("192.0.2.1", request.IpAddress);
        Assert.Equal("user@example.com", request.UserEmail);
        Assert.Equal("idem", request.IdempotencyKey);
        Assert.Equal("corr", request.CorrelationKey);
        Assert.Equal("saga", request.SagaProcessKey);
    }

    [Fact]
    public void Unit_ValuesAreEqual()
    {
        Assert.Equal(Unit.Value, default(Unit));
    }

    private sealed class SampleRequest : MyBaseRequest<string>;
}
