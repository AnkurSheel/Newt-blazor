using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace NetWorthTracker.UI.Feature.Settings;

public partial class Settings
{
    private AppTheme? _selectedTheme;
    private bool _saveFailed;

    [Inject]
    private IJSRuntime JSRuntime { get; set; } = null!;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            var themeId = await JSRuntime.InvokeAsync<string?>("netWorthTrackerTheme.read");
            _selectedTheme = ThemeCatalog.Resolve(themeId);
            StateHasChanged();
        }
    }

    private async Task SelectThemeAsync(ThemeOption option)
    {
        _selectedTheme = option.Theme;
        _saveFailed = !await JSRuntime.InvokeAsync<bool>("netWorthTrackerTheme.apply", option.Id);
    }
}
