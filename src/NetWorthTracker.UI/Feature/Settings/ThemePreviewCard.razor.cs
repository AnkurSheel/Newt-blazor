using Microsoft.AspNetCore.Components;

namespace NetWorthTracker.UI.Feature.Settings;

public partial class ThemePreviewCard
{
    [Parameter]
    [EditorRequired]
    public required string ThemeId { get; set; }

    [Parameter]
    [EditorRequired]
    public required string ThemeName { get; set; }

    [Parameter]
    public bool IsSelected { get; set; }

    [Parameter]
    public EventCallback OnSelected { get; set; }
}
