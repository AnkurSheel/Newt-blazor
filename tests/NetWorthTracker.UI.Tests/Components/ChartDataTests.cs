using System.Globalization;

using NetWorthTracker.UI.Components.Charts;

namespace NetWorthTracker.UI.Tests.Components;

public sealed class ChartDataTests
{
    [Theory]
    [InlineData(99d, 1d, true)]
    [InlineData(0.25d, 0.25d, false)]
    [InlineData(1d, 1d, false)]
    [InlineData(-1d, -1d, false)]
    [InlineData(-1.5d, -1d, true)]
    public void Chart_values_are_limited_to_between_minus_100_and_100_percent(
        double actualValue,
        double expectedDisplayedValue,
        bool expectedOutlier)
    {
        var cappedValue = new ChartData(new DateOnly(2026, 1, 1), actualValue)
            .WithPercentageCap(ChangeBarChart.PercentageCap);

        Assert.Multiple(
            () => Assert.Equal(actualValue, cappedValue.Value),
            () => Assert.Equal(expectedDisplayedValue, cappedValue.DisplayedValue),
            () => Assert.Equal(expectedOutlier, cappedValue.IsPercentageOutlier));
    }

    [Fact]
    public void Chart_tooltip_shows_the_actual_percentage_even_when_the_bar_reaches_its_limit()
    {
        var date = new DateOnly(2026, 1, 1);
        var point = new ChartData(date, 99d);
        var expectedPeriod = date.ToString("MMM yyyy", CultureInfo.CurrentCulture);
        var expectedPercentage = 9900d.ToString("N2", CultureInfo.CurrentCulture);

        var cappedValue = point.WithPercentageCap(ChangeBarChart.PercentageCap);

        Assert.Equal($"{expectedPeriod}: {expectedPercentage}% (capped at ±100%)", cappedValue.Tooltip);
    }
}
