namespace Buseon.Infrastructure.Mediator;

public delegate Task<TResponse> CompiledRequestHandlerDelegate<THandler, TRequest, TResponse>(
    THandler handler,
    TRequest request,
    CancellationToken ct);
