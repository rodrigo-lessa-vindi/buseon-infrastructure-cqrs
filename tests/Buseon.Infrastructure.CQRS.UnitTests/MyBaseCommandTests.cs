using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.Configurations;

namespace Buseon.Infrastructure.CQRS.UnitTests;

public sealed class MyBaseCommandTests
{
    [Fact]
    public void Constructor_KeepsProvidedValues()
    {
        var occurredAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        var command = new SampleBaseCommand(
            "aggregate-1", "message-1", "idem-1", "session-1", "corr-1", "saga-1",
            "app-1", new FixedClock(occurredAt), "user@example.com");

        Assert.Equal("aggregate-1", command.AggregateId);
        Assert.Equal("message-1", command.MessageId);
        Assert.Equal("idem-1", command.IdempotencyKey);
        Assert.Equal("session-1", command.SessionKey);
        Assert.Equal("corr-1", command.CorrelationKey);
        Assert.Equal("saga-1", command.SagaProcessKey);
        Assert.Equal("app-1", command.ApplicationId);
        Assert.Equal("user@example.com", command.UserEmail);
        Assert.Equal(occurredAt, command.OccurredAt);
    }

    [Fact]
    public void Constructor_TakesOccurredAtFromClock()
    {
        var now = new DateTime(2030, 6, 15, 12, 0, 0, DateTimeKind.Utc);

        var command = new SampleBaseCommand("aggregate", clock: new FixedClock(now));

        Assert.Equal(now, command.OccurredAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_GeneratesUlidsForBlankIdentifiers(string? blank)
    {
        var command = new SampleBaseCommand(
            "aggregate", messageId: blank, idempotencyKey: blank, sagaProcessKey: blank);

        Assert.True(Ulid.TryParse(command.MessageId, out _));
        Assert.True(Ulid.TryParse(command.IdempotencyKey, out _));
        Assert.True(Ulid.TryParse(command.SagaProcessKey!, out _));
        Assert.Equal(3, new[] { command.MessageId, command.IdempotencyKey, command.SagaProcessKey }.Distinct().Count());
    }

    [Fact]
    public void Constructor_GeneratesDifferentIdentifiersForEachCommand()
    {
        var first = new SampleBaseCommand("aggregate");
        var second = new SampleBaseCommand("aggregate");

        Assert.NotEqual(first.MessageId, second.MessageId);
        Assert.NotEqual(first.IdempotencyKey, second.IdempotencyKey);
        Assert.NotEqual(first.SagaProcessKey, second.SagaProcessKey);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_UsesApplicationIdProviderForBlankApplicationId(string? blank)
    {
        var command = new SampleBaseCommand("aggregate", applicationId: blank);

        Assert.Equal(ApplicationIdProvider.Get(), command.ApplicationId);
    }

    [Fact]
    public void Constructor_LeavesOptionalKeysNullWhenNotProvided()
    {
        var command = new SampleBaseCommand("aggregate");

        Assert.Null(command.SessionKey);
        Assert.Null(command.CorrelationKey);
        Assert.Null(command.UserEmail);
    }

    [Fact]
    public void Command_IsAnIMyCommandWithUnitResponse()
    {
        IMyRequest<Unit> request = new SampleBaseCommand("aggregate");

        Assert.IsAssignableFrom<IMyCommand>(request);
        Assert.IsAssignableFrom<IMyMessageMetadata>(request);
    }

    [Fact]
    public void MyCommand_AlwaysGeneratesMessageIdAndKeepsOtherValues()
    {
        var command = new SampleCommand("aggregate-9", idempotencyKey: "idem-9", applicationId: "app-9");

        Assert.True(Ulid.TryParse(command.MessageId, out _));
        Assert.Equal("aggregate-9", command.AggregateId);
        Assert.Equal("idem-9", command.IdempotencyKey);
        Assert.Equal("app-9", command.ApplicationId);
    }
}
