using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using NetWorthTracker.UI.Components.Charts;
using NetWorthTracker.UI.Tests.TestHelpers;

using Syncfusion.Blazor;

namespace NetWorthTracker.UI.Tests.Components;

public sealed class ChangeBarChartTests : BunitContext
{
    public ChangeBarChartTests()
    {
        Services.AddSyncfusionBlazor();
        SetRendererInfo(new RendererInfo("WebView", true));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Theory]
    [InlineData(99d, "▲")]
    [InlineData(-1.5d, "▼")]
    public void Values_beyond_the_cap_are_marked_in_their_direction_when_capping_is_enabled(double value, string marker)
    {
        var data = new[]
        {
            new ChartData(new DateOnly(2026, 1, 1), 0.437123d),
            new ChartData(new DateOnly(2026, 2, 1), value)
        };

        var cut = Render<ChangeBarChart>(parameters => parameters
            .Add(component => component.CapValues, true)
            .Add(component => component.Data, data));

        Assert.Single(cut.GetAllByText(marker));
    }

    [Theory]
    [InlineData(1d)]
    [InlineData(-1d)]
    [InlineData(0.5d)]
    public void Values_within_the_cap_are_not_marked_when_capping_is_enabled(double value)
    {
        var data = new[] { new ChartData(new DateOnly(2026, 1, 1), value) };

        var cut = Render<ChangeBarChart>(parameters => parameters
            .Add(component => component.CapValues, true)
            .Add(component => component.Data, data));

        Assert.Multiple(
            () => Assert.Empty(cut.GetAllByText("▲")),
            () => Assert.Empty(cut.GetAllByText("▼")));
    }

    [Fact]
    public void Missing_percentage_has_an_unavailable_marker_at_its_period()
    {
        var unavailablePeriod = new DateOnly(2026, 1, 1);
        var negativePeriod = new DateOnly(2026, 2, 1);
        var data = new[]
        {
            new ChartData(unavailablePeriod, null),
            new ChartData(negativePeriod, -0.5d)
        };

        var cut = Render<ChangeBarChart>(parameters => parameters
            .Add(component => component.CapValues, true)
            .Add(component => component.Data, data));

        var marker = cut.Find("[aria-label='Percentage change unavailable for Jan 2026']");
        Assert.Multiple(
            () => Assert.Equal("—", marker.TextContent),
            () => Assert.Equal("Percentage change unavailable for Jan 2026", marker.GetAttribute("title")),
            () => Assert.Single(cut.GetAllByText("— indicates an unavailable percentage change.")));
    }

    [Fact]
    public void Zero_percentage_has_an_explicit_zero_marker()
    {
        var period = new DateOnly(2026, 1, 1);
        var data = new[] { new ChartData(period, 0d) };

        var cut = Render<ChangeBarChart>(parameters => parameters
            .Add(component => component.CapValues, true)
            .Add(component => component.Data, data));

        Assert.Equal(
            "0%",
            cut.Find("[aria-label='Percentage change is zero for Jan 2026']").TextContent);
    }

    [Theory]
    [InlineData(0.437123d, "43.71%")]
    [InlineData(1.50321d, "150.32%")]
    [InlineData(-1.50321d, "-150.32%")]
    public void Actual_values_are_not_shown_as_labels_without_hover(double value, string formattedValue)
    {
        var data = new[] { new ChartData(new DateOnly(2026, 1, 1), value) };

        var cut = Render<ChangeBarChart>(parameters => parameters
            .Add(component => component.CapValues, true)
            .Add(component => component.Format, "p")
            .Add(component => component.Data, data));

        Assert.Empty(cut.GetAllByText(formattedValue));
    }

    [Fact]
    public void Values_remain_uncapped_and_unmarked_when_capping_is_disabled()
    {
        var data = new[] { new ChartData(new DateOnly(2026, 1, 1), 150d) };

        var cut = Render<ChangeBarChart>(parameters => parameters
            .Add(component => component.Data, data));

        Assert.Multiple(
            () => Assert.Empty(cut.GetAllByText("▲")),
            () => Assert.Empty(cut.GetAllByText("▼")),
            () => Assert.Contains(cut.GetAllByRole("img"),
                element => element.GetAttribute("aria-label")?.Contains("150", StringComparison.Ordinal) == true));
    }
}