using Buseon.Infrastructure.Abstractions;
using Buseon.Infrastructure.CQRS.Queries;
using Buseon.Infrastructure.CQRS.Queries.Results;

namespace Buseon.Infrastructure.CQRS.UnitTests;

public sealed class PagedQueryTests
{
    [Fact]
    public void PagedQuery_StoresSpecificationAndPaging()
    {
        var specification = new AnySpecification();

        var query = new MyPagedQuery<SampleEntity>
        {
            Specification = specification,
            PageNumber = 2,
            PageSize = 50
        };

        Assert.Same(specification, query.Specification);
        Assert.Equal(2, query.PageNumber);
        Assert.Equal(50, query.PageSize);
    }

    [Fact]
    public void PagedQuery_IsAQueryReturningAPagedResult()
    {
        var query = new MyPagedQuery<SampleEntity> { Specification = new AnySpecification() };

        Assert.IsAssignableFrom<IMyQuery<MyPagedResult<SampleEntity>>>(query);
        Assert.IsAssignableFrom<IMyPagedQuery<SampleEntity>>(query);
    }

    [Fact]
    public void OrderedPagedQuery_StoresSortingCriteriaAndInheritsPaging()
    {
        var query = new MyOrderedPagedQuery<SampleEntity>
        {
            Specification = new AnySpecification(),
            PageNumber = 1,
            PageSize = 10,
            SortingCriteria = e => e.GetHashCode()
        };

        Assert.NotNull(query.SortingCriteria);
        Assert.IsAssignableFrom<MyPagedQuery<SampleEntity>>(query);
        Assert.Equal(10, query.PageSize);
    }

    [Fact]
    public void Specification_ExposesItsPredicate()
    {
        var predicate = new AnySpecification().SatisfiedBy().Compile();

        Assert.True(predicate(new SampleEntity()));
    }
}
