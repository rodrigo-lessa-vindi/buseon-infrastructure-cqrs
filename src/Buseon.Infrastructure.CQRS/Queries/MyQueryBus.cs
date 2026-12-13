using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.CQRS.Queries.Results;

namespace Buseon.Infrastructure.CQRS.Queries;

public class MyQueryBus : IMyQueryBus
{
    public Task<TResponse> Send<TQuery, TResponse>(TQuery query, CancellationToken cancellationToken = default) where TQuery : IMyQuery<TResponse>
    {
        throw new NotImplementedException();
    }

    public Task<MyPagedResult<TResponse>> SendOrderedPagedQuery<TQuery, TResponse>(TQuery query, CancellationToken cancellationToken = default)
        where TQuery : MyOrderedPagedQuery<TResponse>
        where TResponse : class
    {
        throw new NotImplementedException();
    }

    public Task<MyPagedResult<TResponse>> SendPagedQuery<TQuery, TResponse>(TQuery query, CancellationToken cancellationToken = default)
        where TQuery : MyPagedQuery<TResponse>
        where TResponse : class
    {
        throw new NotImplementedException();
    }
}