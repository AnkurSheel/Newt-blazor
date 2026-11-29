using Microsoft.AspNetCore.Components;

using NetWorthTracker.UI.Components.Charts;

using Syncfusion.Blazor.Charts;

namespace NetWorthTracker.Stories.Components;

public partial class CumulativeAreaChartStoryHost : ComponentBase
{
    private IReadOnlyList<ChartData> _chartData = [];
    private string? _dataError;
    private int _revision;

    [Parameter]
    public string Data { get; set; } = string.Empty;

    [Parameter]
    public string Title { get; set; } = string.Empty;

    [Parameter]
    public string Format { get; set; } = string.Empty;

    [Parameter]
    public IntervalType IntervalType { get; set; }

    [Parameter]
    public string LabelFormat { get; set; } = string.Empty;

    [Parameter]
    public bool ShowMarkers { get; set; }

    protected override void OnParametersSet()
    {
        if (!ChartStoryData.TryParse(Data, out var points))
        {
            _dataError = "Use one date and value per line: yyyy-MM-dd, value. Leave value empty when unavailable.";
            return;
        }

        _chartData = points;
        _dataError = null;
        _revision++;
    }
}
