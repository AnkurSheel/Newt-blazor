using Microsoft.AspNetCore.Components;

namespace NetWorthTracker.Stories.Stories;

public partial class MonthNavigation_stories
{
    private DateOnly _selectedDate = new(2026, 6, 1);
    private EventCallback<DateOnly> _selectMonth;

    protected override void OnInitialized()
    {
        _selectMonth = EventCallback.Factory.Create<DateOnly>(this, OnDateChanged);
    }

    private void OnDateChanged(DateOnly selectedDate)
    {
        _selectedDate = selectedDate;
    }
}
