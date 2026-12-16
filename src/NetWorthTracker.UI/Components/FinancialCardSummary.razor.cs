using Microsoft.AspNetCore.Components;

using NetWorthTracker.Business.Features.FinancialSummary.Api;

namespace NetWorthTracker.UI.Components;

public partial class FinancialCardSummary : ComponentBase
{
    [Parameter]
    public decimal? Amount { get; set; }

    [Parameter]
    public float? PercentageChange { get; set; }

    [Parameter]
    public decimal? AbsoluteChange { get; set; }

    [Parameter]
    public ChangeDirection Direction { get; set; }

    [Parameter]
    public SummaryType SummaryType { get; set; }

    private PillVariant GetChangeVariant()
    {
        return Direction switch
        {
            ChangeDirection.Positive => PillVariant.Positive,
            ChangeDirection.Negative => PillVariant.Negative,
            _ => PillVariant.Neutral
        };
    }

    private string GetCardCssClass()
    {
        return SummaryType switch
        {
            SummaryType.ASSET => "bg-metric-asset-background/20 text-metric-asset border-metric-asset-outline/20",
            SummaryType.LIABILITY => "bg-metric-liability-background/20 text-metric-liability border-metric-liability-outline/20",
            SummaryType.NETWORTH => "bg-metric-net-worth-background/20 text-metric-net-worth border-metric-net-worth-outline/20",
            _ => "bg-background-page text-foreground-muted border-outline"
        };
    }

    private string GetFormattedAmount(decimal? amount)
    {
        return amount == null ? "No Data" : amount.Value.ToString("C0");
    }

    private string GetFormattedPercentageChange()
    {
        if (!PercentageChange.HasValue)
        {
            return "Unavailable";
        }

        var formattedPercentageChange = PercentageChange.Value.ToString("P2");
        return PercentageChange switch
        {
            > 0 => $"↑ {formattedPercentageChange}",
            < 0 => $"↓ {formattedPercentageChange}",
            _ => $"→ {formattedPercentageChange}"
        };
    }

    private string GetTitle()
    {
        return SummaryType switch
        {
            SummaryType.ASSET => "Assets",
            SummaryType.LIABILITY => "Debts",
            SummaryType.NETWORTH => "Networth",
            _ => throw new ArgumentOutOfRangeException()
        };
    }

    private string GetFormattedAbsoluteChange()
    {
        if (!AbsoluteChange.HasValue || Direction == ChangeDirection.Unavailable)
        {
            return "Unavailable";
        }

        var formattedAbsoluteChange = Math.Abs(AbsoluteChange.Value).ToString("C0");
        return Direction == ChangeDirection.Negative ? $"-{formattedAbsoluteChange}" : $"+{formattedAbsoluteChange}";
    }

    private string GetPercentageChangeLabel()
    {
        var label = SummaryType == SummaryType.LIABILITY
            ? "Liability balance percentage change"
            : $"{GetTitle()} percentage change";
        return $"{label}: {GetFormattedPercentageChange()}";
    }

    private string GetAbsoluteChangeLabel()
    {
        var label = SummaryType == SummaryType.LIABILITY
            ? "Liability impact on net worth"
            : $"{GetTitle()} change";
        return $"{label}: {GetFormattedAbsoluteChange()}";
    }
}
