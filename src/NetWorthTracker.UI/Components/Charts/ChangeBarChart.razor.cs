using Microsoft.AspNetCore.Components;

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

    private void OnDataLabelRender(TextRenderEventArgs args)
    {
        args.Cancel = !Data[args.Point.Index].WithPercentageCap(PercentageCap).IsPercentageOutlier;
    }
}
