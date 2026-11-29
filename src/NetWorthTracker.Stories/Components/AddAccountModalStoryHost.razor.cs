using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace NetWorthTracker.Stories.Components;

public partial class AddAccountModalStoryHost : ComponentBase
{
    [Inject]
    private IJSRuntime JSRuntime { get; set; } = null!;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            // Keep the dialog's scroll container usable in short previews.
            await JSRuntime.InvokeVoidAsync("eval", "document.querySelector('.e-dialog .e-dlg-content > div')?.setAttribute('inert', '')");
        }
    }
}
