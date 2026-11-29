using Microsoft.AspNetCore.Components;

namespace NetWorthTracker.Stories.Components;

public partial class AccountNameStoryHost : ComponentBase
{
    private static readonly DateOnly SelectedDate = new(2026, 6, 1);

    [Parameter]
    public string Name { get; set; } = string.Empty;

    [Parameter]
    public bool Closed { get; set; }
}
