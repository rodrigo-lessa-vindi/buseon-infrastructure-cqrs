namespace Buseon.Infrastructure.UnitTests;

public sealed class MyClockTests
{
    [Fact]
    public void UtcNow_ReturnsCurrentUtcTime()
    {
        var before = DateTime.UtcNow;

        var now = new MyClock().UtcNow();

        var after = DateTime.UtcNow;
        Assert.Equal(DateTimeKind.Utc, now.Kind);
        Assert.InRange(now, before, after);
    }
}
