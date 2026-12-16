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
    private readonly DateOnly _selectedDate = new DateOnly(2026, 6, 1);

    [Fact]
    public async Task No_data_is_displayed_when_the_selected_month_has_no_summary()
    {
        var financialSummaryService = new Mock<IFinancialSummaryService>();
        financialSummaryService.Setup(service => service.GetMonthlySummary(_selectedDate))
            .ReturnsAsync((MonthlySummaryDTO)null!);
        financialSummaryService.Setup(service => service.GetMonthlyNetworthChangeAsync(_selectedDate))
            .ReturnsAsync(MonthlyNetworthChangeDTO.Default);
        Services.AddSingleton(financialSummaryService.Object);

        var cut = Render<CascadingValue<DateOnly>>(parameters => parameters
            .Add(component => component.Value, _selectedDate)
            .AddChildContent<FinancialSummaryContainer>());

        await cut.WaitForAssertionAsync(() =>
        {
            Assert.Multiple(
                () => Assert.Equal(
                    3,
                    cut.GetAllByText("No Data")
                        .Count),
                () => Assert.Single(cut.GetAllByText("Assets")),
                () => Assert.Single(cut.GetAllByText("Debts")),
                () => Assert.Single(cut.GetAllByText("Networth")));
        });
    }

    [Fact]
    public async Task Recorded_zero_summary_is_displayed_when_prior_month_is_unavailable()
    {
        var financialSummaryService = new Mock<IFinancialSummaryService>();
        financialSummaryService.Setup(service => service.GetMonthlySummary(_selectedDate))
            .ReturnsAsync(new MonthlySummaryDTO(_selectedDate, 0m, 0m));
        financialSummaryService.Setup(service => service.GetMonthlyNetworthChangeAsync(_selectedDate))
            .ReturnsAsync(MonthlyNetworthChangeDTO.Default);
        Services.AddSingleton(financialSummaryService.Object);

        var cut = Render<CascadingValue<DateOnly>>(parameters => parameters
            .Add(component => component.Value, _selectedDate)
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
