using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.CQRS.Commands;
using Buseon.Infrastructure.CQRS.Queries.Specifications;
using System.Linq.Expressions;

namespace Buseon.Infrastructure.CQRS.UnitTests;

internal sealed class FixedClock(DateTime now) : IClock
{
    public DateTime UtcNow() => now;
}

internal sealed class SampleBaseCommand(
    string aggregateId,
    string? messageId = null,
    string? idempotencyKey = null,
    string? sessionKey = null,
    string? correlationKey = null,
    string? sagaProcessKey = null,
    string? applicationId = null,
    IClock? clock = null,
    string? userEmail = null)
    : MyBaseCommand(
        aggregateId, messageId, idempotencyKey, sessionKey, correlationKey,
        sagaProcessKey, applicationId, clock ?? new FixedClock(DateTime.UtcNow), userEmail);

internal sealed class SampleCommand(
    string aggregateId,
    string? idempotencyKey = null,
    string? applicationId = null,
    IClock? clock = null)
    : MyCommand(aggregateId, idempotencyKey, null, null, null, applicationId, clock ?? new FixedClock(DateTime.UtcNow));

internal sealed class SampleEntity;

internal sealed class AnySpecification : IMySpecification<SampleEntity>
{
    public Expression<Func<SampleEntity, bool>> SatisfiedBy() => _ => true;
}
