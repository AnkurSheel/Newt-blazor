using Bunit;

using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.UI.Components;
using NetWorthTracker.UI.Tests.TestHelpers;

namespace NetWorthTracker.UI.Tests.Components;

public sealed class FinancialCardSummaryTests : BunitContext
{
    [Fact]
    public void Both_changes_are_unavailable_when_the_comparison_is_unavailable()
    {
        var cut = Render<FinancialCardSummary>(parameters => parameters
            .Add(component => component.SummaryType, SummaryType.LIABILITY)
            .Add(component => component.PercentageChange, (float?)null)
            .Add(component => component.AbsoluteChange, (decimal?)null)
            .Add(component => component.Direction, ChangeDirection.Unavailable));

        Assert.Equal(2, cut.GetAllByText("Unavailable").Count);
    }

    [Fact]
    public void Known_liability_impact_is_shown_when_percentage_is_unavailable()
    {
        var cut = Render<FinancialCardSummary>(parameters => parameters
            .Add(component => component.SummaryType, SummaryType.LIABILITY)
            .Add(component => component.PercentageChange, (float?)null)
            .Add(component => component.AbsoluteChange, 50m)
            .Add(component => component.Direction, ChangeDirection.Negative));

        Assert.Multiple(
            () => Assert.Single(cut.GetAllByText("Unavailable")),
            () => Assert.Single(cut.GetAllByText($"-{50m.ToString("C0")}")));
    }

    [Fact]
    public void Zero_changes_are_shown_when_there_is_no_change()
    {
        var cut = Render<FinancialCardSummary>(parameters => parameters
            .Add(component => component.SummaryType, SummaryType.LIABILITY)
            .Add(component => component.PercentageChange, (float?)0f)
            .Add(component => component.AbsoluteChange, 0m)
            .Add(component => component.Direction, ChangeDirection.Zero));

        Assert.Multiple(
            () => Assert.Single(cut.GetAllByText($"→ {0f.ToString("P2")}")),
            () => Assert.Single(cut.GetAllByText($"+{0m.ToString("C0")}")));
    }
}
