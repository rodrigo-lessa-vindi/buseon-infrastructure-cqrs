using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.Mediator.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Buseon.Infrastructure.Mediator;

public sealed class MyMediator : IMyMediator
{
    private readonly IServiceProvider _serviceProvider;

    public MyMediator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task<TResponse> SendAsync<TResponse>(
        IMyRequest<TResponse> request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var dispatcherType = typeof(IMyRequestDispatcher<,>)
            .MakeGenericType(request.GetType(), typeof(TResponse));
        var dispatcher = (IMyRequestDispatcher)_serviceProvider.GetRequiredService(dispatcherType);
        var response = await dispatcher.DispatchAsync(request, ct).ConfigureAwait(false);

        return (TResponse)response!;
    }
}
