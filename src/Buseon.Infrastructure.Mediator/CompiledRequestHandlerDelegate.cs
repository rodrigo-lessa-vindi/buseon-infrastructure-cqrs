namespace Buseon.Infrastructure.Mediator;

public delegate Task<object?> CompiledRequestHandlerDelegate(object request, CancellationToken ct);