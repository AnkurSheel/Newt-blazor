using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

using Syncfusion.Blazor.Charts;

namespace NetWorthTracker.UI.Components.Charts;

public partial class ChangeBarChart
{
    public const double PercentageCap = 1d;

    [Parameter]
    public string Title { get; set; } = string.Empty;

    [Parameter]
    public string Format { get; set; } = string.Empty;

    [Parameter]
    public IReadOnlyList<ChartData> Data { get; set; } = new List<ChartData>();

    [Parameter]
    public IntervalType IntervalType { get; set; }

    [Parameter]
    public string LabelFormat { get; set; } = string.Empty;

    [Parameter]
    public bool CapValues { get; set; }

    private IReadOnlyList<ChartData> DisplayData =>
        CapValues
            ? Data.Select(point => point.WithPercentageCap(PercentageCap)).ToList()
            : Data;

    private RenderFragment PercentageStatusAnnotations => builder =>
    {
        if (!CapValues)
        {
            return;
        }

        foreach (var point in Data.Where(point => !point.Value.HasValue || point.Value == 0d))
        {
            AddPercentageStatusAnnotation(builder, point);
        }
    };

    private RenderFragment PercentageStatusExplanation => builder =>
    {
        if (!CapValues || Data.All(point => point.Value.HasValue))
        {
            return;
        }

        builder.OpenElement(0, "p");
        builder.AddAttribute(1, "class", "text-[10px] text-foreground-muted");
        builder.AddContent(2, "— indicates an unavailable percentage change.");
        builder.CloseElement();
    };

    private void OnDataLabelRender(TextRenderEventArgs args)
    {
        args.Cancel = !Data[args.Point.Index].WithPercentageCap(PercentageCap).IsPercentageOutlier;
    }

    private static void AddPercentageStatusAnnotation(RenderTreeBuilder builder, ChartData point)
    {
        var description = point.Value.HasValue
            ? $"Percentage change is zero for {point.Period:MMM yyyy}"
            : $"Percentage change unavailable for {point.Period:MMM yyyy}";

        builder.OpenComponent<ChartAnnotation>(0);
        builder.AddAttribute(1, nameof(ChartAnnotation.X), point.AxisPeriod.ToDateTime(TimeOnly.MinValue));
        builder.AddAttribute(2, nameof(ChartAnnotation.Y), "0");
        builder.AddAttribute(3, nameof(ChartAnnotation.CoordinateUnits), Units.Point);
        builder.AddAttribute(4, nameof(ChartAnnotation.Region), Regions.Series);
        builder.AddAttribute(5, nameof(ChartAnnotation.Description), description);
        builder.AddAttribute(6, nameof(ChartAnnotation.ContentTemplate), (RenderFragment)(contentBuilder =>
        {
            contentBuilder.OpenElement(0, "span");
            contentBuilder.AddAttribute(
                1,
                "class",
                "px-1 rounded text-xs font-semibold text-foreground-muted bg-background-page/90");
            contentBuilder.AddAttribute(2, "title", description);
            contentBuilder.AddAttribute(3, "aria-label", description);
            contentBuilder.AddContent(4, point.Value.HasValue ? "0%" : "—");
            contentBuilder.CloseElement();
        }));
        builder.CloseComponent();
    }
}
