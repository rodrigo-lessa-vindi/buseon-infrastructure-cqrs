using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.CQRS.Queries.Specifications;
using Buseon.Infrastructure.CQRS.Queries.Results;

namespace Buseon.Infrastructure.CQRS.Queries;

public class MyPagedQuery<T> : IMyPagedQuery<T>, IMyQuery<MyPagedResult<T>> where T : class
{
    public required IMySpecification<T> Specification { get; set; }
    public int PageSize { get; set; }
    public int PageNumber { get; set; }
}
