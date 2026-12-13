using Buseon.Infrastructure.Abstractions;

namespace Buseon.Infrastructure.Mediator.Abstractions;  

public interface IMyRequestDispatcher
{
    Task<object?> DispatchAsync(object request, CancellationToken cancellationToken);
}

public interface IMyRequestDispatcher<in TRequest, TResponse> : IMyRequestDispatcher
    where TRequest : IMyRequest<TResponse>
{
    Task<TResponse> DispatchAsync(
        TRequest request,
        CancellationToken cancellationToken);
}
