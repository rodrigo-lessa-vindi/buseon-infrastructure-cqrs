using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.WebContext.Abstractions;

namespace Buseon.Infrastructure.WebContext.RequestsContext;

/// <summary>
/// Pipeline Behavior to Enrich Commands
/// </summary>
public class MyRequestContextBehavior<TRequest, TResponse>(IMyRequestContextBundle contextBundle)
    : IMyPipelineBehavior<TRequest, TResponse>
    where TRequest : class
{
    public async Task<TResponse> HandleAsync(TRequest request,
        MyRequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is IMyRequestContextProperties requestContext)
        {
            requestContext.ClientApplication = contextBundle.ClientApplication;
            requestContext.IpAddress = contextBundle.IpAddress;
            requestContext.UserEmail = contextBundle.UserEmail;

            requestContext.IdempotencyKey = contextBundle.IdempotencyKey;
            requestContext.CorrelationKey = contextBundle.CorrelationKey;
            requestContext.SagaProcessKey = contextBundle.SagaProcessKey;
        }

        return await next();
    }
}
