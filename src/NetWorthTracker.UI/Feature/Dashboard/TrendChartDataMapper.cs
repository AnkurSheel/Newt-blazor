using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.UI.Components.Charts;

namespace NetWorthTracker.UI.Feature.Dashboard;

internal sealed record TrendChartData(
    IReadOnlyList<ChartData> PercentChange,
    IReadOnlyList<ChartData> AbsoluteChange,
    IReadOnlyList<ChartData> Cumulative)
{
    public static TrendChartData Empty { get; } = new([], [], []);
}

internal static class TrendChartDataMapper
{
    public static TrendChartData Map(IReadOnlyList<TrendDTO> trends, bool yearly)
    {
        return new TrendChartData(
            MapSeries(trends, x => x.NetWorthPercentChange, yearly),
            MapSeries(trends, x => (double?)x.AbsoluteNetWorthChange, yearly),
            MapSeries(trends, x => (double)x.CumulativeNetWorth, yearly));
    }

    private static IReadOnlyList<ChartData> MapSeries(
        IReadOnlyList<TrendDTO> trends,
        Func<TrendDTO, double?> selectValue,
        bool yearly)
    {
        var data = new List<ChartData>();
        for (var i = 0; i < trends.Count; i++)
        {
            var trend = trends[i];
            if (i > 0)
            {
                AddMissingPeriods(data, trends[i - 1].SelectedDate, trend.SelectedDate, yearly);
            }

            // Keep annual points a full year apart even when the latest year is incomplete.
            var period = trend.SelectedDate;
            data.Add(
                new ChartData(period, selectValue(trend))
                {
                    AxisPeriod = yearly ? new DateOnly(period.Year, 1, 1) : period
                });
        }

        return data;
    }

    private static void AddMissingPeriods(
        ICollection<ChartData> data,
        DateOnly previousPeriod,
        DateOnly currentPeriod,
        bool yearly)
    {
        var periodDifference = yearly
            ? currentPeriod.Year - previousPeriod.Year
            : (currentPeriod.Year - previousPeriod.Year) * 12 + currentPeriod.Month - previousPeriod.Month;
        var direction = Math.Sign(periodDifference);

        for (var offset = 1; offset < Math.Abs(periodDifference); offset++)
        {
            var missingPeriod = yearly
                ? new DateOnly(previousPeriod.Year + direction * offset, 1, 1)
                : previousPeriod.AddMonths(direction * offset);
            data.Add(new ChartData(missingPeriod, null));
        }
    }
}
