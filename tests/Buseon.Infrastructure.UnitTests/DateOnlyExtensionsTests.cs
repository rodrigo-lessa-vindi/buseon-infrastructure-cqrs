using Buseon.Infrastructure.Extensions;

namespace Buseon.Infrastructure.UnitTests;

public sealed class DateOnlyExtensionsTests
{
    [Fact]
    public void ToISOShortDateString_FormatsAsYearMonthDayWithLeadingZeros()
    {
        Assert.Equal("2026-03-07", new DateOnly(2026, 3, 7).ToISOShortDateString());
    }

    [Fact]
    public void FromISOShortDateStringToDateOnly_ParsesValidString()
    {
        Assert.Equal(new DateOnly(2026, 12, 31), "2026-12-31".FromISOShortDateStringToDateOnly());
    }

    [Theory]
    [InlineData("31/12/2026")]
    [InlineData("2026-1-1")]
    [InlineData("not-a-date")]
    public void FromISOShortDateStringToDateOnly_ThrowsForInvalidFormat(string value)
    {
        Assert.Throws<FormatException>(() => value.FromISOShortDateStringToDateOnly());
    }

    [Fact]
    public void ToAndFromISOShortDateString_RoundTrips()
    {
        var date = new DateOnly(1999, 1, 2);

        Assert.Equal(date, date.ToISOShortDateString().FromISOShortDateStringToDateOnly());
    }

    [Fact]
    public void TryFromISOShortDateStringToDateOnly_ReturnsTrueAndValueForValidString()
    {
        var success = "2026-02-28".TryFromISOShortDateStringToDateOnly(out var result);

        Assert.True(success);
        Assert.Equal(new DateOnly(2026, 2, 28), result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void TryFromISOShortDateStringToDateOnly_ReturnsFalseForNullOrEmpty(string? value)
    {
        var success = value!.TryFromISOShortDateStringToDateOnly(out var result);

        Assert.False(success);
        Assert.Equal(default, result);
    }

    [Theory]
    [InlineData("2026-02-30")]
    [InlineData("26-02-10")]
    [InlineData("garbage")]
    public void TryFromISOShortDateStringToDateOnly_ReturnsFalseForInvalidString(string value)
    {
        Assert.False(value.TryFromISOShortDateStringToDateOnly(out _));
    }
}
