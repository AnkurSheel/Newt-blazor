using Microsoft.AspNetCore.Components;

using NetWorthTracker.Stories.Services;

namespace NetWorthTracker.Stories.Components;

public partial class MonthlyCheckInStoryHost : ComponentBase
{
    [Inject]
    private AccountStoryService Accounts { get; set; } = null!;

    [Parameter]
    public bool Empty { get; set; }

    protected override void OnParametersSet()
    {
        Accounts.Empty = Empty;
    }
}
