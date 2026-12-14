using Buseon.Infrastructure.CQRS.Queries.Results;

namespace Buseon.Infrastructure.CQRS.UnitTests;

public sealed class PagedResultTests
{
    [Fact]
    public void Details_DefaultConstructor_StartsEmpty()
    {
        var details = new MyPagedResultDetails();

        Assert.Equal(0, details.PageNumber);
        Assert.Equal(0, details.PageSize);
        Assert.Equal(0, details.PageCount);
        Assert.Equal(0L, details.TotalRecords);
    }

    [Theory]
    [InlineData(1, 10, 0, 0)]
    [InlineData(1, 10, 1, 1)]
    [InlineData(1, 10, 10, 1)]
    [InlineData(1, 10, 11, 2)]
    [InlineData(3, 25, 101, 5)]
    public void Details_Constructor_CalculatesPageCountRoundingUp(int page, int size, long total, int expectedPages)
    {
        var details = new MyPagedResultDetails(page, size, total);

        Assert.Equal(page, details.PageNumber);
        Assert.Equal(size, details.PageSize);
        Assert.Equal(total, details.TotalRecords);
        Assert.Equal(expectedPages, details.PageCount);
    }

    [Fact]
    public void Details_SupportsTotalsBeyondIntRange()
    {
        var details = new MyPagedResultDetails(1, 1_000_000, 5_000_000_000L);

        Assert.Equal(5_000, details.PageCount);
        Assert.Equal(5_000_000_000L, details.TotalRecords);
    }

    [Fact]
    public void Result_ReturnsTheRecordsItWasCreatedWith()
    {
        var records = new[] { new SampleEntity(), new SampleEntity() };

        var result = new MyPagedResult<SampleEntity>(records);

        Assert.Same(records, result.GetRecords());
    }

    [Fact]
    public void Result_ExposesEmptyPaginationDetails()
    {
        IMyPagedResult<SampleEntity> result = new MyPagedResult<SampleEntity>([]);

        var pagination = result.GetPagination();

        Assert.NotNull(pagination);
        Assert.Equal(0, pagination.PageCount);
        Assert.Equal(0L, pagination.TotalRecords);
        Assert.Same(pagination, result.GetPagination());
    }
}
