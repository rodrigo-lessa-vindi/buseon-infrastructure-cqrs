namespace Buseon.Infrastructure.CQRS.Queries.Results;

public interface IMyPagedResult<T>
{
    IEnumerable<T> GetRecords();
    MyPagedResultDetails GetPagination();
}