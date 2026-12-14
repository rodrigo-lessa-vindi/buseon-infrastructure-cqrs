using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.CQRS.Events;

namespace Buseon.Infrastructure.CQRS.UnitTests;

public sealed class MyBaseEventTests
{
    [Fact]
    public void Properties_StoreAssignedValues()
    {
        var occurredAt = new DateTime(2026, 5, 6, 7, 8, 9, DateTimeKind.Utc);

        var @event = new SampleEvent
        {
            MessageId = "message",
            AggregateId = "aggregate",
            ApplicationId = "app",
            IdempotencyKey = "idem",
            SessionKey = "session",
            CorrelationKey = "corr",
            SagaProcessKey = "saga",
            UserEmail = "user@example.com",
            OccurredAt = occurredAt
        };

        Assert.Equal("message", @event.MessageId);
        Assert.Equal("aggregate", @event.AggregateId);
        Assert.Equal("app", @event.ApplicationId);
        Assert.Equal("idem", @event.IdempotencyKey);
        Assert.Equal("session", @event.SessionKey);
        Assert.Equal("corr", @event.CorrelationKey);
        Assert.Equal("saga", @event.SagaProcessKey);
        Assert.Equal("user@example.com", @event.UserEmail);
        Assert.Equal(occurredAt, @event.OccurredAt);
        Assert.IsAssignableFrom<IMyEvent>(@event);
    }

    [Fact]
    public void OptionalProperties_AreNullByDefault()
    {
        var @event = new SampleEvent
        {
            MessageId = "m", AggregateId = "a", ApplicationId = "app", IdempotencyKey = "i"
        };

        Assert.Null(@event.SessionKey);
        Assert.Null(@event.CorrelationKey);
        Assert.Null(@event.SagaProcessKey);
        Assert.Null(@event.UserEmail);
    }

    private sealed class SampleEvent : MyBaseEvent;
}
