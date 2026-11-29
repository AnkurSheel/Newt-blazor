using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.UI.Components;
using NetWorthTracker.UI.Tests.TestHelpers;

namespace NetWorthTracker.UI.Tests.Components;

public sealed class FinancialSummaryContainerTests : BunitContext
{
    [Fact]
    public async Task No_data_is_displayed_when_the_selected_month_has_no_summary()
    {
        var selectedDate = new DateOnly(2026, 6, 1);
        var financialSummaryService = new Mock<IFinancialSummaryService>();
        financialSummaryService.Setup(service => service.GetMonthlySummary(selectedDate))
            .ReturnsAsync((MonthlySummaryDTO)null!);
        financialSummaryService.Setup(service => service.GetMonthlyNetworthChangeAsync(selectedDate))
            .ReturnsAsync(MonthlyNetworthChangeDTO.Default);
        Services.AddSingleton(financialSummaryService.Object);

        var cut = Render<CascadingValue<DateOnly>>(parameters => parameters
            .Add(component => component.Value, selectedDate)
            .AddChildContent<FinancialSummaryContainer>());

        await cut.WaitForAssertionAsync(() =>
        {
            Assert.Multiple(
                () => Assert.Contains("No data", cut.Markup),
                () => Assert.Empty(cut.FindComponents<FinancialCardSummary>()));
        });
    }

    [Fact]
    public async Task Recorded_zero_summary_is_displayed_when_prior_month_is_unavailable()
    {
        var selectedDate = new DateOnly(2026, 6, 1);
        var financialSummaryService = new Mock<IFinancialSummaryService>();
        financialSummaryService.Setup(service => service.GetMonthlySummary(selectedDate))
            .ReturnsAsync(new MonthlySummaryDTO(selectedDate, 0m, 0m));
        financialSummaryService.Setup(service => service.GetMonthlyNetworthChangeAsync(selectedDate))
            .ReturnsAsync(MonthlyNetworthChangeDTO.Default);
        Services.AddSingleton(financialSummaryService.Object);

        var cut = Render<CascadingValue<DateOnly>>(parameters => parameters
            .Add(component => component.Value, selectedDate)
            .AddChildContent<FinancialSummaryContainer>());

        await cut.WaitForAssertionAsync(() =>
        {
            Assert.Multiple(
                () => Assert.DoesNotContain("No data", cut.Markup),
                () => Assert.Contains(0m.ToString("C0"), cut.Markup),
                () => Assert.Equal(6, cut.GetAllByText("Unavailable").Count));
        });
    }

}
