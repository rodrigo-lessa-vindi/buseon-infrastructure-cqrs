using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.Mediator.Registration;

namespace Buseon.Infrastructure.Mediator;

public sealed class MyMediator : IMyMediator
{
    private readonly IServiceProvider _serviceProvider;
    private readonly MyHandlerRegistry _registry;

    public MyMediator(IServiceProvider serviceProvider, MyHandlerRegistry registry)
    {
        _serviceProvider = serviceProvider;
        _registry = registry;
    }

    public async Task<TResponse> SendAsync<TResponse>(
        IMyRequest<TResponse> request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var dispatcher = _registry.Get(request.GetType());
        var response = await dispatcher.DispatchAsync(_serviceProvider, request, ct).ConfigureAwait(false);

        return (TResponse)response!;
    }
}
