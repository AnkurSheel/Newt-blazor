using Bunit;

using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.UI.Components;

namespace NetWorthTracker.UI.Tests.Components;

public sealed class FinancialCardSummaryTests : BunitContext
{
    [Fact]
    public void Liability_percentage_describes_balance_change_and_dollar_value_is_net_worth_impact()
    {
        var cut = Render<FinancialCardSummary>(parameters => parameters
            .Add(component => component.SummaryType, SummaryType.LIABILITY)
            .Add(component => component.Amount, 200m)
            .Add(component => component.PercentageChange, 0.25f)
            .Add(component => component.AbsoluteChange, 50m));

        Assert.Multiple(
            () => Assert.Equal(
                "Liability balance percentage change: ↑ 25.00%",
                cut.Find("[aria-label='Liability balance percentage change: ↑ 25.00%']")
                    .GetAttribute("aria-label")),
            () => Assert.Equal(
                $"Liability impact on net worth: -{50m.ToString("C0")}",
                cut.Find("[aria-label^='Liability impact on net worth:']").GetAttribute("aria-label")));
    }

    [Fact]
    public void Known_liability_impact_is_shown_when_percentage_is_unavailable()
    {
        var cut = Render<FinancialCardSummary>(parameters => parameters
            .Add(component => component.SummaryType, SummaryType.LIABILITY)
            .Add(component => component.Amount, 200m)
            .Add(component => component.PercentageChange, (float?)null)
            .Add(component => component.AbsoluteChange, 50m));

        Assert.Multiple(
            () => Assert.Contains("Unavailable", cut.Markup),
            () => Assert.Equal(
                $"Liability impact on net worth: -{50m.ToString("C0")}",
                cut.Find("[aria-label^='Liability impact on net worth:']").GetAttribute("aria-label")));
    }
}
