using Microsoft.AspNetCore.Components;

using NetWorthTracker.Business.Features.Accounts.Api;

namespace NetWorthTracker.UI.Feature.Account;

public partial class AccountActions
{
    [Parameter]
    [EditorRequired]
    public AccountResponseDTO Account { get; set; } = null!;

    [Parameter]
    public EventCallback<AccountResponseDTO> OnClose { get; set; }

    private Task RequestClosureAsync()
    {
        return OnClose.InvokeAsync(Account);
    }
}
