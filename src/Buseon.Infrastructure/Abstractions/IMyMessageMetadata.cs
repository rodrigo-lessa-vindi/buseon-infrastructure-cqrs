namespace Buseon.Infrastructure.Abstractions;

/// <summary>Metadata required on commands and events for tracing and idempotency.</summary>
public interface IMyMessageMetadata
{
    string MessageId { get; set; }
    string AggregateId { get; set; }
    string ApplicationId { get; set; }
    string IdempotencyKey { get; set; }

    string? SessionKey { get; set; }
    string? CorrelationKey { get; set; }
    string? SagaProcessKey { get; set; }
    string? UserEmail { get; set; }
    DateTime OccurredAt { get; set; }
}
