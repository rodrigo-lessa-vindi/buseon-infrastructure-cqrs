using Buseon.Infrastructure.CQRS.Queries.Specifications;

namespace Buseon.Infrastructure.CQRS.Queries;

public interface IMyPagedQuery<T> where T : class
{
    IMySpecification<T> Specification { get; set; }
    int PageSize { get; set; }
    int PageNumber { get; set; }
}