using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.TestHelpers;
using NetWorthTracker.UI.Common;
using NetWorthTracker.UI.Components.Charts;
using NetWorthTracker.UI.Tests.TestHelpers;

namespace NetWorthTracker.UI.Tests.Feature.Dashboard;

public sealed class DashboardTests : BunitContext
{
    [Fact]
    public void Both_net_worth_charts_include_the_new_local_month_before_utc_midnight()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(2), "Test", "Test");
        var clock = new FixedClock(
            new DateTimeOffset(
                2026,
                12,
                31,
                23,
                0,
                0,
                TimeSpan.Zero),
            zone);
        var month = new DateOnly(2027, 1, 1);
        var summaries = new Mock<IFinancialSummaryService>();
        summaries.Setup(service => service.GetMonthlyNetworthChangeAsync(It.IsAny<DateOnly>()))
            .ReturnsAsync(MonthlyNetworthChangeDTO.Default);
        summaries.Setup(service => service.GetMonthlyTrendsAsync(It.IsAny<DateOnly>()))
            .ReturnsAsync((DateOnly date) => new[] { new TrendDTO(date, 125m, null, null) });
        summaries.Setup(service => service.GetYearlyTrendsAsync(It.IsAny<DateOnly>()))
            .ReturnsAsync((DateOnly date) => new[] { new TrendDTO(date, 125m, null, null) });
        this.ConfigureServices(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton(summaries.Object);
        });
        Services.GetRequiredService<NavigationManager>()
            .NavigateTo("/dashboard");

        IRenderedComponent<Routes> page = Render<Routes>();

        IEnumerable<DateOnly> periods = page.FindComponents<CumulativeAreaChart>()
            .Select(chart => Assert.Single(chart.Instance.Data)
                .Period);
        Assert.Equal([month, month], periods);
    }
}
