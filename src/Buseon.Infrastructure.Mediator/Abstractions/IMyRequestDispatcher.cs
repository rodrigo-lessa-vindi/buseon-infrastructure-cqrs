namespace Buseon.Infrastructure.Mediator.Abstractions;  

public interface IMyRequestDispatcher
{
    Task<object?> DispatchAsync(IServiceProvider serviceProvider, object request, CancellationToken cancellationToken);
}
