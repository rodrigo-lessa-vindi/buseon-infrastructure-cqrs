using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.CQRS.Queries.Results;

namespace Buseon.Infrastructure.CQRS.Queries;

public interface IMyQueryBus
{
    Task<TResponse> Send<TQuery, TResponse>(
        TQuery query,
        CancellationToken cancellationToken = default)
        where TQuery : IMyQuery<TResponse>;

    Task<MyPagedResult<TResponse>> SendPagedQuery<TQuery, TResponse>(
        TQuery query,
        CancellationToken cancellationToken = default)
        where TQuery : MyPagedQuery<TResponse> where TResponse : class;

    Task<MyPagedResult<TResponse>> SendOrderedPagedQuery<TQuery, TResponse>(
        TQuery query,
        CancellationToken cancellationToken = default)
        where TQuery : MyOrderedPagedQuery<TResponse> where TResponse : class;   
}