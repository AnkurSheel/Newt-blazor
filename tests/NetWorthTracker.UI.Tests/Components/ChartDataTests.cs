using System.Globalization;

using NetWorthTracker.UI.Components.Charts;

namespace NetWorthTracker.UI.Tests.Components;

public sealed class ChartDataTests
{
    [Theory]
    [InlineData(99d, 1d, true)]
    [InlineData(1d, 1d, false)]
    [InlineData(-1d, -1d, false)]
    [InlineData(-1.5d, -1d, true)]
    public void Percentage_value_is_capped_only_when_beyond_the_limit(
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
    public void Percentage_outlier_tooltip_keeps_the_actual_value()
    {
        var date = new DateOnly(2026, 1, 1);
        var point = new ChartData(date, 99d);
        var expectedPeriod = date.ToString("MMM yyyy", CultureInfo.CurrentCulture);
        var expectedPercentage = 9900d.ToString("N2", CultureInfo.CurrentCulture);

        var cappedValue = point.WithPercentageCap(ChangeBarChart.PercentageCap);

        Assert.Equal($"{expectedPeriod}: {expectedPercentage}% (capped at ±100%)", cappedValue.Tooltip);
    }
}
