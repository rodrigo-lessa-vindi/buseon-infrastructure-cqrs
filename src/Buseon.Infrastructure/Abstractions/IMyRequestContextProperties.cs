namespace Buseon.Infrastructure.Abstractions;

/// <summary>HTTP request context values copied onto a request before its handler runs.</summary>
public interface IMyRequestContextProperties
{
    string? ClientApplication { get; set; }
    string? IpAddress { get; set; }
    string? UserEmail { get; set; }
    string? IdempotencyKey { get; set; }
    string? CorrelationKey { get; set; }
    string? SagaProcessKey { get; set; }
}
