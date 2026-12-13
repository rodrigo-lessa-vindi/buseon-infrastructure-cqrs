using Buseon.Infrastructure.WebContext.Abstractions;

namespace Buseon.Infrastructure.WebContext.RequestsContext;

public class MyRequestContextBundle: IMyRequestContextBundle
{
    public string? ClientApplication { get; set; } // Client application name
    public string? IpAddress { get; set; } // Client or user IP address

    public string? UserEmail { get; set; } // User email address

    public string? IdempotencyKey { get; set; }
    public string? CorrelationKey { get; set; }
    public string? SagaProcessKey { get; set; }
}