using Microsoft.AspNetCore.Components;

namespace NetWorthTracker.UI.Feature.Account;

public partial class AccountName
{
    [Parameter]
    [EditorRequired]
    public required string Name { get; set; }
}
