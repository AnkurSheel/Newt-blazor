using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.UI.Components.Charts;
using NetWorthTracker.UI.Feature.Dashboard;

namespace NetWorthTracker.UI.Tests.Feature.Dashboard;

public sealed class TrendChartDataMapperTests
{
    [Fact]
    public void Annual_charts_space_December_and_the_following_January_a_year_apart()
    {
        var december = new DateOnly(2026, 12, 1);
        var january = new DateOnly(2027, 1, 1);
        DateOnly[] expected = [new(2026, 1, 1), january];

        var result = TrendChartDataMapper.Map(
            [new TrendDTO(december, 100m, 10m, 0.1f), new TrendDTO(january, 120m, 20m, 0.2f)],
            true);

        Assert.Multiple(
            () => Assert.Equal(expected, result.Cumulative.Select(point => point.AxisPeriod)),
            () => Assert.Equal(expected, result.AbsoluteChange.Select(point => point.AxisPeriod)),
            () => Assert.Equal(
                expected,
                result.PercentChange.Select(point => point.WithPercentageCap(1)
                    .AxisPeriod)));
    }

    [Fact]
    public void Chart_values_preserve_every_dollar_even_for_large_amounts()
    {
        var period = new DateOnly(2026, 6, 1);

        var result = TrendChartDataMapper.Map([new TrendDTO(period, 33554433m, -16777217m, -0.25f)], false);

        Assert.Multiple(
            () => Assert.Equal((period, 33554433d), Point(Assert.Single(result.Cumulative))),
            () => Assert.Equal((period, -16777217d), Point(Assert.Single(result.AbsoluteChange))),
            () => Assert.Equal((period, -0.25d), Point(Assert.Single(result.PercentChange))));
    }

    [Fact]
    public void Charts_have_no_values_when_there_are_no_trends()
    {
        var result = TrendChartDataMapper.Map([], false);

        Assert.Multiple(
            () => Assert.Empty(result.Cumulative),
            () => Assert.Empty(result.AbsoluteChange),
            () => Assert.Empty(result.PercentChange));
    }

    [Fact]
    public void Charts_keep_months_in_the_order_received()
    {
        var june = new DateOnly(2026, 6, 1);
        var may = new DateOnly(2026, 5, 1);

        var result = TrendChartDataMapper.Map(
            [new TrendDTO(june, 200m, -50m, -0.25f), new TrendDTO(may, 250m, 100m, 0.5f)],
            false);

        Assert.Multiple(
            () => Assert.Equal([(june, 200d), (may, 250d)], result.Cumulative.Select(Point)),
            () => Assert.Equal([(june, -50d), (may, 100d)], result.AbsoluteChange.Select(Point)),
            () => Assert.Equal([(june, -0.25d), (may, 0.5d)], result.PercentChange.Select(Point)));
    }

    [Theory]
    [InlineData(false, 2026, 3, 2026, 2)]
    [InlineData(true, 2028, 6, 2027, 1)]
    public void All_charts_leave_gaps_for_missing_months_or_years(
        bool yearly,
        int nextYear,
        int nextMonth,
        int gapYear,
        int gapMonth
    )
    {
        var first = new DateOnly(2026, 1, 1);
        var next = new DateOnly(nextYear, nextMonth, 1);
        var gap = new DateOnly(gapYear, gapMonth, 1);

        var result = TrendChartDataMapper.Map(
            [new TrendDTO(first, 100m, null, null), new TrendDTO(next, 300m, null, null)],
            yearly);

        Assert.Multiple(
            () => Assert.Equal([(first, 100d), (gap, null), (next, 300d)], result.Cumulative.Select(Point)),
            () => Assert.Equal([(first, null), (gap, null), (next, null)], result.AbsoluteChange.Select(Point)),
            () => Assert.Equal([(first, null), (gap, null), (next, null)], result.PercentChange.Select(Point)));
    }

    [Theory]
    [InlineData(false, 1, 2, 3, 4)]
    [InlineData(false, 4, 3, 2, 1)]
    [InlineData(true, 1, 2, 3, 4)]
    [InlineData(true, 4, 3, 2, 1)]
    public void Gaps_for_consecutive_missing_months_or_years_follow_the_direction_of_the_chart(
        bool yearly,
        int start,
        int firstMissing,
        int secondMissing,
        int end
    )
    {
        var first = Period(yearly, start);
        var gap1 = Period(yearly, firstMissing);
        var gap2 = Period(yearly, secondMissing);
        var last = Period(yearly, end);

        var result = TrendChartDataMapper.Map(
            [new TrendDTO(first, 100m, -25m, -0.25f), new TrendDTO(last, 150m, 50m, 0.5f)],
            yearly);

        Assert.Multiple(
            () => Assert.Equal(
                [(first, 100d), (gap1, null), (gap2, null), (last, 150d)],
                result.Cumulative.Select(Point)),
            () => Assert.Equal(
                [(first, -25d), (gap1, null), (gap2, null), (last, 50d)],
                result.AbsoluteChange.Select(Point)),
            () => Assert.Equal(
                [(first, -0.25d), (gap1, null), (gap2, null), (last, 0.5d)],
                result.PercentChange.Select(Point)));
    }

    private static DateOnly Period(bool yearly, int index)
    {
        return yearly ? new DateOnly(2020 + index, 1, 1) : new DateOnly(2026, index, 1);
    }

    private static (DateOnly, double?) Point(ChartData data)
    {
        return (data.Period, data.Value);
    }
}
