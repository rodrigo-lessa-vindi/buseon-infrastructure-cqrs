namespace Buseon.Infrastructure.Mediator;

public delegate Task<object?> CompiledRequestHandlerDelegate(
    object handler,
    object request,
    CancellationToken ct);
