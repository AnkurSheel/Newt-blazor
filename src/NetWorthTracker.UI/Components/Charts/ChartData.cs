namespace NetWorthTracker.UI.Components.Charts;

public class ChartData
{
    public ChartData(DateOnly period, double value)
    {
        Period = period;
        Value = value;
        DisplayedValue = value;
    }

    public string Color => Value >= 0 ? "var(--color-chart-positive)" : "var(--color-chart-negative)";

    public DateOnly Period { get; }

    public double Value { get; }

    public double DisplayedValue { get; private set; }

    public bool IsPercentageOutlier { get; private set; }

    public string OutlierLabel => IsPercentageOutlier ? Value > 0 ? "▲" : "▼" : string.Empty;

    public string Tooltip { get; private set; } = string.Empty;

    public ChartData WithPercentageCap(double cap)
    {
        var isOutlier = Math.Abs(Value) > cap;
        var displayedValue = Math.Clamp(Value, -cap, cap);

        var capped = new ChartData(Period, Value)
        {
            DisplayedValue = displayedValue,
            IsPercentageOutlier = isOutlier,
            Tooltip = $"{Period:MMM yyyy}: {Value * 100:N2}%"
                + (isOutlier ? " (capped at ±100%)" : string.Empty)
        };

        return capped;
    }
}
