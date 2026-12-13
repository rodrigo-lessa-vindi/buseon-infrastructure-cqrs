using Buseon.Infrastructure.Abstractions;
//using Buseon.Infrastructure.Mediator.Abstractions;
using Buseon.Infrastructure.Mediator.Registration;
//using Microsoft.Extensions.DependencyInjection;

namespace Buseon.Infrastructure.Mediator;

public sealed class MyMediator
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
        var handler = _registry.Get(request.GetType());
        var response = await handler(request, ct).ConfigureAwait(false);

        return (TResponse)response!;
    }
}

// public class OldMediator(IServiceProvider provider) : IMyMediator
// {
//     public Task<TResponse> SendAsync<TResponse>(
//         IMyRequest<TResponse> request,
//         CancellationToken cancellationToken = default)
//     {
//         var requestType = request.GetType();

//         var executorType = typeof(IMyRequestDispatcher<,>)
//             .MakeGenericType(requestType, typeof(TResponse));

//         dynamic executor = provider.GetRequiredService(executorType);

//         return executor.Execute((dynamic)request, cancellationToken);
//     }
// }