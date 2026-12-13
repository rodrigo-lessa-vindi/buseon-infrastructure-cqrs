using System.Diagnostics.CodeAnalysis;
using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.Mediator.Abstractions;
using Buseon.Infrastructure.Mediator.Registration;
using Microsoft.Extensions.DependencyInjection;

namespace Buseon.Infrastructure.Mediator;

[ExcludeFromCodeCoverage]
public class MyRequestDispatcher<TRequest, TResponse>
    : IMyRequestDispatcher<TRequest, TResponse>
    where TRequest : IMyRequest<TResponse>
{
    private readonly IEnumerable<IMyPipelineBehavior<TRequest, TResponse>> _behaviors;
    private readonly MyHandlerRegistry _registry;
    private readonly IServiceProvider _serviceProvider;

    public MyRequestDispatcher(
        IEnumerable<IMyPipelineBehavior<TRequest, TResponse>> behaviors,
        MyHandlerRegistry registry,
        IServiceProvider serviceProvider)
    {
        _behaviors = behaviors;
        _registry = registry;
        _serviceProvider = serviceProvider;
    }

    public Task<TResponse> DispatchAsync(
        TRequest request,
        CancellationToken cancellationToken)
    {
        MyRequestHandlerDelegate<TResponse> handlerDelegate =
            async () =>
            {
                var registration = _registry.Get(typeof(TRequest));
                var handler = _serviceProvider.GetRequiredService(registration.HandlerType);
                var response = await registration.Invoke(handler, request, cancellationToken)
                    .ConfigureAwait(false);
                return (TResponse)response!;
            };

        foreach (var behavior in _behaviors.Reverse())
        {
            var next = handlerDelegate;

            handlerDelegate = () =>
                behavior.HandleAsync(request, next, cancellationToken);
        }

        return handlerDelegate();
    }

    async Task<object?> IMyRequestDispatcher.DispatchAsync(object request, CancellationToken cancellationToken) =>
        await DispatchAsync((TRequest)request, cancellationToken).ConfigureAwait(false);
}
