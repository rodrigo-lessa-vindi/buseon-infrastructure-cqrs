using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.Mediator.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Buseon.Infrastructure.Mediator;

/// <summary>A cached request route with a compiled handler call.</summary>
public sealed class MyRequestDispatcher<TRequest, TResponse, THandler> : IMyRequestDispatcher
    where TRequest : IMyRequest<TResponse>
    where THandler : class, IMyRequestHandler<TRequest, TResponse>
{
    private readonly CompiledRequestHandlerDelegate<THandler, TRequest, TResponse> _handlerInvoker;

    public MyRequestDispatcher(
        CompiledRequestHandlerDelegate<THandler, TRequest, TResponse> handlerInvoker)
    {
        _handlerInvoker = handlerInvoker;
    }

    public async Task<object?> DispatchAsync(
        IServiceProvider serviceProvider,
        object request,
        CancellationToken cancellationToken)
    {
        var typedRequest = (TRequest)request;
        var handler = serviceProvider.GetRequiredService<THandler>();
        MyRequestHandlerDelegate<TResponse> next =
            () => _handlerInvoker(handler, typedRequest, cancellationToken);

        var behaviors = serviceProvider.GetServices<IMyPipelineBehavior<TRequest, TResponse>>();
        foreach (var behavior in behaviors.Reverse())
        {
            var following = next;
            next = () => behavior.HandleAsync(typedRequest, following, cancellationToken);
        }

        return await next().ConfigureAwait(false);
    }
}
