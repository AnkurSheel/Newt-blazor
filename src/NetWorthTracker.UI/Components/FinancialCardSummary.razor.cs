using Microsoft.AspNetCore.Components;

using NetWorthTracker.Business.Features.FinancialSummary.Api;

namespace NetWorthTracker.UI.Components;

public partial class FinancialCardSummary : ComponentBase
{
    [Parameter]
    public decimal Amount { get; set; }

    [Parameter]
    public float? PercentageChange { get; set; }

    [Parameter]
    public decimal? AbsoluteChange { get; set; }

    [Parameter]
    public SummaryType SummaryType { get; set; }

    private string GetChangeCssClass()
    {
        var impactOnNetWorth = GetDollarImpact();
        if (!impactOnNetWorth.HasValue || impactOnNetWorth == 0)
        {
            return "text-foreground-muted bg-background-page border-outline";
        }

        return impactOnNetWorth > 0
            ? "bg-financial-positive-emphasis/10 text-financial-positive border-financial-positive-emphasis/20"
            : "bg-trend-negative-emphasis/10 text-trend-negative border-trend-negative-emphasis/20";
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

    private string GetFormattedAmount(decimal amount)
    {
        return amount.ToString("C0");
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

    private decimal? GetDollarImpact()
    {
        return AbsoluteChange.HasValue
            ? SummaryType == SummaryType.LIABILITY ? -AbsoluteChange.Value : AbsoluteChange.Value
            : null;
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
        var impactOnNetWorth = GetDollarImpact();
        if (!impactOnNetWorth.HasValue)
        {
            return "Unavailable";
        }

        var formattedAbsoluteChange = Math.Abs(impactOnNetWorth.Value).ToString("C0");
        return impactOnNetWorth >= 0 ? $"+{formattedAbsoluteChange}" : $"-{formattedAbsoluteChange}";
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
