using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.Exceptions;
using Buseon.Infrastructure.Validation;
using FluentValidation;
using FluentValidation.Results;

namespace Buseon.Infrastructure.Validation.UnitTests;

public sealed class MyRequestValidationBehaviorTests
{
    [Fact]
    public async Task HandleAsync_CallsNextWhenThereAreNoValidators()
    {
        var behavior = new MyRequestValidationBehavior<PlainRequest, string>([]);

        var result = await behavior.HandleAsync(new PlainRequest(), () => Task.FromResult("ok"), CancellationToken.None);

        Assert.Equal("ok", result);
    }

    [Fact]
    public async Task HandleAsync_CallsNextWhenAllValidatorsPass()
    {
        var behavior = new MyRequestValidationBehavior<PlainRequest, string>(
            [new StubValidator<PlainRequest>(), new StubValidator<PlainRequest>()]);

        var result = await behavior.HandleAsync(new PlainRequest(), () => Task.FromResult("ok"), CancellationToken.None);

        Assert.Equal("ok", result);
    }

    [Fact]
    public async Task HandleAsync_ThrowsValidationExceptionWithAllFailuresAndSkipsNext()
    {
        var nextCalled = false;
        var behavior = new MyRequestValidationBehavior<PlainRequest, string>(
        [
            new StubValidator<PlainRequest>(new ValidationFailure("A", "A is invalid")),
            new StubValidator<PlainRequest>(new ValidationFailure("B", "B is invalid"))
        ]);

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => behavior.HandleAsync(new PlainRequest(), () =>
            {
                nextCalled = true;
                return Task.FromResult("ok");
            }, CancellationToken.None));

        Assert.False(nextCalled);
        Assert.IsType<ValidationException>(exception);
        Assert.Equal(["A", "B"], exception.Errors.Select(e => e.PropertyName));
    }

    [Fact]
    public async Task HandleAsync_ThrowsFrustratedCommandExecutionExceptionForCommands()
    {
        var behavior = new MyRequestValidationBehavior<SampleCommand, Unit>(
            [new StubValidator<SampleCommand>(new ValidationFailure("A", "invalid"))]);

        await Assert.ThrowsAsync<FrustratedCommandExecutionException>(
            () => behavior.HandleAsync(new SampleCommand(), () => Task.FromResult(Unit.Value), CancellationToken.None));
    }

    [Fact]
    public async Task HandleAsync_ThrowsFrustratedQueryExecutionExceptionForQueries()
    {
        var behavior = new MyRequestValidationBehavior<SampleQuery, int>(
            [new StubValidator<SampleQuery>(new ValidationFailure("A", "invalid"))]);

        var exception = await Assert.ThrowsAsync<FrustratedQueryExecutionException>(
            () => behavior.HandleAsync(new SampleQuery(), () => Task.FromResult(1), CancellationToken.None));

        Assert.Single(exception.Errors);
    }

    [Fact]
    public async Task HandleAsync_PassesCancellationTokenToValidators()
    {
        using var cancellation = new CancellationTokenSource();
        var validator = new StubValidator<PlainRequest>();
        var behavior = new MyRequestValidationBehavior<PlainRequest, string>([validator]);

        await behavior.HandleAsync(new PlainRequest(), () => Task.FromResult("ok"), cancellation.Token);

        Assert.Equal(cancellation.Token, validator.ReceivedToken);
    }

    [Fact]
    public async Task HandleAsync_PropagatesExceptionFromNext()
    {
        var behavior = new MyRequestValidationBehavior<PlainRequest, string>([new StubValidator<PlainRequest>()]);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => behavior.HandleAsync(
                new PlainRequest(),
                () => throw new InvalidOperationException("boom"),
                CancellationToken.None));
    }

    private sealed class PlainRequest;

    private sealed class SampleQuery : IMyQuery<int>;

    private sealed class SampleCommand : IMyCommand
    {
        public string MessageId { get; set; } = "m";
        public string AggregateId { get; set; } = "a";
        public string ApplicationId { get; set; } = "app";
        public string IdempotencyKey { get; set; } = "i";
        public string? SessionKey { get; set; }
        public string? CorrelationKey { get; set; }
        public string? SagaProcessKey { get; set; }
        public string? UserEmail { get; set; }
        public DateTime OccurredAt { get; set; }
    }

    private sealed class StubValidator<T>(params ValidationFailure[] failures) : AbstractValidator<T>
    {
        public CancellationToken ReceivedToken { get; private set; }

        public override Task<ValidationResult> ValidateAsync(
            ValidationContext<T> context, CancellationToken cancellation = default)
        {
            ReceivedToken = cancellation;
            return Task.FromResult(new ValidationResult(failures));
        }
    }
}
