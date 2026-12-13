using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.Mediator.Registration;

namespace Buseon.Infrastructure.Mediator;

public sealed class MyMediator : IMyMediator
{
    private readonly MyHandlerRegistry _registry;

    public MyMediator(MyHandlerRegistry registry)
    {
        _registry = registry;
    }

    public async Task<TResponse> SendAsync<TResponse>(
        IMyRequest<TResponse> request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var handler = _registry.Get(request.GetType());
        var response = await handler(request, ct).ConfigureAwait(false);

        return (TResponse)response!;
    }
}
