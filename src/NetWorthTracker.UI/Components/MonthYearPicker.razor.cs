using Microsoft.AspNetCore.Components;

namespace NetWorthTracker.UI.Components;

public partial class MonthYearPicker
{
    [Parameter]
    public DateTime Min { get; set; } = new(1900, 1, 1);

    [Parameter]
    public DateTime Max { get; set; } = new(2099, 12, 31);

    [Parameter]
    public string Label { get; set; } = "Select Date";

    [Parameter]
    public DateOnly? Value { get; set; }

    [Parameter]
    public EventCallback<DateOnly?> ValueChanged { get; set; }

    [Parameter]
    public EventCallback<DateOnly> NonNullableValueChanged { get; set; }

    private async Task OnValueChanged(DateOnly? newValue)
    {
        Value = newValue;

        if (ValueChanged.HasDelegate)
        {
            await ValueChanged.InvokeAsync(newValue);
        }

        if (newValue.HasValue && NonNullableValueChanged.HasDelegate)
        {
            await NonNullableValueChanged.InvokeAsync(newValue.Value);
        }
    }
}
