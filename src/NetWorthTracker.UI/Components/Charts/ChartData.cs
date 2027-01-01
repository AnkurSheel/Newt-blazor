namespace NetWorthTracker.UI.Components.Charts;

public class ChartData
{
    public ChartData(DateOnly period, double? value)
    {
        Period = period;
        AxisPeriod = period;
        Value = value;
        DisplayedValue = value;
    }

    public string Color => Value.GetValueOrDefault() >= 0 ? "var(--color-chart-positive)" : "var(--color-chart-negative)";

    public DateOnly Period { get; }

    public DateOnly AxisPeriod { get; init; }

    public double? Value { get; }

    public double? DisplayedValue { get; private set; }

    public bool IsPercentageOutlier { get; private set; }

    public string OutlierLabel => IsPercentageOutlier ? Value > 0 ? "▲" : "▼" : string.Empty;

    public string Tooltip { get; private set; } = string.Empty;

    public ChartData WithPercentageCap(double cap)
    {
        var isOutlier = Value.HasValue && Math.Abs(Value.Value) > cap;
        double? displayedValue = Value.HasValue ? Math.Clamp(Value.Value, -cap, cap) : null;

        var capped = new ChartData(Period, Value)
        {
            AxisPeriod = AxisPeriod,
            DisplayedValue = displayedValue,
            IsPercentageOutlier = isOutlier,
            Tooltip = Value.HasValue
                ? $"{Period:MMM yyyy}: {Value.Value * 100:N2}%"
                  + (isOutlier ? " (capped at ±100%)" : string.Empty)
                : string.Empty
        };

        return capped;
    }
}
