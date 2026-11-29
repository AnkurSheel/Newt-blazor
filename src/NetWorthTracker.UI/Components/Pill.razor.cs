using Microsoft.AspNetCore.Components;

namespace NetWorthTracker.UI.Components;

public partial class Pill : ComponentBase
{
    [Parameter]
    public PillVariant Variant { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    private string GetVariantCssClasses()
    {
        return Variant switch
        {
            PillVariant.Neutral => "text-foreground-muted bg-background-page border-outline",
            PillVariant.Positive => "bg-financial-positive-emphasis/10 text-financial-positive border-financial-positive-emphasis/20",
            PillVariant.Negative => "bg-trend-negative-emphasis/10 text-trend-negative border-trend-negative-emphasis/20",
            _ => throw new ArgumentOutOfRangeException(nameof(Variant), Variant, "Unknown pill variant.")
        };
    }
}
