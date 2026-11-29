using System.Globalization;

using NetWorthTracker.UI.Components.Charts;

namespace NetWorthTracker.Stories.Components;

internal static class ChartStoryData
{
    public static bool TryParse(string? data, out IReadOnlyList<ChartData> result)
    {
        var points = new List<ChartData>();
        foreach (var line in (data ?? string.Empty).Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            string[] fields = line.Split(',', StringSplitOptions.TrimEntries);
            double value = 0;
            if (fields.Length != 2
                || !DateOnly.TryParseExact(fields[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var period)
                || (fields[1].Length > 0
                    && (!double.TryParse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                        || !double.IsFinite(value))))
            {
                result = [];
                return false;
            }

            double? parsedValue = fields[1].Length == 0 ? null : value;
            points.Add(new ChartData(period, parsedValue));
        }

        result = points;
        return true;
    }
}
