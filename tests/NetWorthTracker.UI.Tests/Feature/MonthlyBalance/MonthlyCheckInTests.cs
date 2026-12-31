using System.Globalization;

using AngleSharp.Dom;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Business.Results;
using NetWorthTracker.UI.Common;
using NetWorthTracker.UI.Tests.TestHelpers;

namespace NetWorthTracker.UI.Tests.Feature.MonthlyBalance;

public sealed class MonthlyCheckInTests : BunitContext
{
    [Fact]
    public async Task A_late_response_for_the_previous_month_does_not_replace_the_selected_month()
    {
        var june = new DateOnly(2026, 6, 1);
        var pending = new TaskCompletionSource<IReadOnlyList<MonthlyCheckinResponseDTO>>();
        var balances = new Mock<IMonthlyBalanceQueryService>();
        balances.Setup(service => service.GetMonthlyBalancesForMonthAsync(june))
            .Returns(pending.Task);
        balances.Setup(service => service.GetMonthlyBalancesForMonthAsync(june.AddMonths(1)))
            .ReturnsAsync([new MonthlyCheckinResponseDTO(2, "July account", AccountType.ASSET, 50m)]);
        var summaries = new Mock<IFinancialSummaryService>();
        summaries.Setup(service => service.GetMonthlyNetworthChangeAsync(It.IsAny<DateOnly>()))
            .ReturnsAsync(MonthlyNetworthChangeDTO.Default);
        this.ConfigureServices(services =>
        {
            services.AddSingleton(balances.Object);
            services.AddSingleton(summaries.Object);
            services.AddSingleton(Mock.Of<IMonthlyBalancePersistenceService>());
        });
        IRenderedComponent<Routes> page = OpenCheckIn();
        await page.GetByRole("button", "Next month")
            .ClickAsync();
        await page.WaitForAssertionAsync(() => Assert.Contains("July account", page.Markup));

        await page.InvokeAsync(() => pending.SetResult(
            [new MonthlyCheckinResponseDTO(1, "June account", AccountType.ASSET, 20m)]));

        Assert.Contains("July account", page.Markup);
        Assert.DoesNotContain("June account", page.Markup);
    }

    [Theory]
    [InlineData(null, "No Data")]
    [InlineData(0, "$0.00")]
    [InlineData(234, "$234.00")]
    public async Task Account_balances_refresh_when_the_next_month_is_selected(int? balance, string expectedBalance)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-NZ");
        var app = OpenCheckInWithBalances(juneBalance: 800m, julyBalance: balance);
        Assert.Contains("June account", app.Markup);
        Assert.DoesNotContain("July account", app.Markup);

        await app.GetByRole("button", "Next month").ClickAsync();

        await app.WaitForAssertionAsync(() =>
        {
            var julyRow = Assert.Single(app.FindAll("tbody tr"), row => row.TextContent.Contains("July account"));
            Assert.Multiple(
                () => Assert.Contains(expectedBalance, julyRow.TextContent),
                () => Assert.DoesNotContain("June account", app.Markup));
        });
    }

    [Fact]
    public async Task Adding_a_balance_is_enabled_when_none_is_recorded_for_the_selected_month()
    {
        var app = OpenCheckInWithBalances(juneBalance: 234m, julyBalance: null);

        await app.GetByRole("button", "Next month").ClickAsync();

        await app.WaitForAssertionAsync(() => Assert.False(
            app.GetByRole("button", "+ Balance")
                .HasAttribute("disabled")));
    }

    [Fact]
    public async Task Adding_another_balance_is_disabled_even_when_the_recorded_balance_is_zero()
    {
        var app = OpenCheckInWithBalances(juneBalance: null, julyBalance: 0m);

        await app.GetByRole("button", "Next month").ClickAsync();

        await app.WaitForAssertionAsync(() => Assert.True(
            app.GetByRole("button", "+ Balance")
                .HasAttribute("disabled")));
    }

    [Theory]
    [InlineData(null, "No Data")]
    [InlineData(0, "$0")]
    [InlineData(234, "$234")]
    public async Task Displayed_net_worth_updates_when_the_next_month_is_selected(int? balance, string expectedSummary)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-NZ");
        var june = new DateOnly(2026, 6, 1);
        var july = june.AddMonths(1);
        var balances = new Mock<IMonthlyBalanceQueryService>();
        balances.Setup(service => service.GetMonthlyBalancesForMonthAsync(It.IsAny<DateOnly>())).ReturnsAsync([]);
        var summaries = new Mock<IFinancialSummaryService>();
        summaries.Setup(service => service.GetMonthlySummary(june))
            .ReturnsAsync(new MonthlySummaryDTO(june, 800m, 0m));
        summaries.Setup(service => service.GetMonthlyNetworthChangeAsync(It.IsAny<DateOnly>()))
            .ReturnsAsync(MonthlyNetworthChangeDTO.Default);
        summaries.Setup(service => service.GetMonthlySummary(july))
            .ReturnsAsync(balance is int amount ? new MonthlySummaryDTO(july, amount, 0m) : null);
        this.ConfigureServices(services =>
        {
            services.AddSingleton(balances.Object);
            services.AddSingleton(summaries.Object);
            services.AddSingleton(Mock.Of<IMonthlyBalancePersistenceService>());
        });
        IRenderedComponent<Routes> app = OpenCheckIn();

        await app.GetByRole("button", "Next month")
            .ClickAsync();

        await app.WaitForAssertionAsync(() => Assert.Equal(expectedSummary, NetWorth(app)));
    }

    [Fact]
    public async Task Monthly_check_in_saves_and_displays_the_balance_for_the_selected_past_month()
    {
        var month = new DateOnly(2026, 5, 1);
        const int accountId = 12;
        const decimal amount = 432m;
        var balances = new Mock<IMonthlyBalanceQueryService>();
        var summaries = new Mock<IFinancialSummaryService>();
        decimal? recorded = null;
        balances.Setup(service => service.GetMonthlyBalancesForMonthAsync(month.AddMonths(1)))
            .ReturnsAsync([new MonthlyCheckinResponseDTO(accountId, "Checking", AccountType.ASSET, null)]);
        summaries.Setup(service => service.GetMonthlyNetworthChangeAsync(month.AddMonths(1)))
            .ReturnsAsync(MonthlyNetworthChangeDTO.Default);
        balances.Setup(service => service.GetMonthlyBalancesForMonthAsync(month))
            .ReturnsAsync(() =>
            [
                new MonthlyCheckinResponseDTO(5, "Cash", AccountType.ASSET, 20m),
                new MonthlyCheckinResponseDTO(accountId, "Checking", AccountType.ASSET, recorded)
            ]);
        var persistence = new Mock<IMonthlyBalancePersistenceService>();
        persistence.Setup(service => service.AddMonthlyBalanceAsync(
                It.Is<MonthlyBalanceCreateDTO>(balance
                    => balance.AccountId == accountId && balance.BalanceDate == month && balance.Amount == amount)))
            .Callback(() => recorded = amount)
            .ReturnsAsync(Result.Success());
        summaries.Setup(service => service.GetMonthlySummary(month))
            .ReturnsAsync(() => new MonthlySummaryDTO(month, 20m + (recorded ?? 0m), 0m));
        summaries.Setup(service => service.GetMonthlyNetworthChangeAsync(month))
            .ReturnsAsync(() => new MonthlyNetworthChangeDTO(
                month,
                recorded,
                null,
                0m,
                null,
                recorded,
                null));
        summaries.Setup(service
                => service.GetChangeDirection(SummaryType.NETWORTH, It.IsAny<MonthlyNetworthChangeDTO>()))
            .Returns(ChangeDirection.Positive);

        this.ConfigureServices(services =>
        {
            services.AddSingleton(persistence.Object);
            services.AddSingleton(balances.Object);
            services.AddSingleton(summaries.Object);
        });
        IRenderedComponent<Routes> page = OpenCheckIn();
        await CheckingRow(page)
            .QuerySelector("button")!.ClickAsync();
        await page.GetByRole("button", "Cancel")
            .ClickAsync();
        await page.GetByRole("button", "Previous month")
            .ClickAsync();
        await page.WaitForAssertionAsync(() => Assert.Contains("Cash", page.Markup));
        await CheckingRow(page)
            .QuerySelector("button")!.ClickAsync();
        var dialog = page.GetByLabelText("Balance Amount")
            .Closest("[role='dialog']")!;
        Assert.Contains("Checking", dialog.TextContent);
        Assert.Contains(month.ToString("MMMM yyyy"), dialog.TextContent);
        Assert.Empty(dialog.QuerySelectorAll("select, input:not([type='number']):not([type='hidden'])"));
        await page.GetByLabelText("Balance Amount")
            .ChangeAsync(new ChangeEventArgs { Value = "432" });

        await page.GetByRole("button", "Save Balance")
            .ClickAsync();

        await page.WaitForAssertionAsync(() =>
        {
            var row = CheckingRow(page);
            Assert.Multiple(
                () => Assert.Equal(452m.ToString("C0"), NetWorth(page)),
                () => Assert.Contains(
                    $"+{amount:C0}",
                    page.GetByText("Networth", "div")
                        .ParentElement!.TextContent),
                () => Assert.Contains(amount.ToString("C2"), row.TextContent),
                () => Assert.True(row.QuerySelector("button")!.HasAttribute("disabled")),
                () => Assert.Empty(page.GetAllByRole("button", "Save Balance")));
        });
    }

    private static string NetWorth(IRenderedComponent<Routes> page)
    {
        var title = page.GetByText("Networth", "div");

        return title.ParentElement!.QuerySelector("span")!.TextContent.Trim();
    }

    private IRenderedComponent<Routes> OpenCheckInWithBalances(decimal? juneBalance, decimal? julyBalance)
    {
        var june = new DateOnly(2026, 6, 1);
        var july = june.AddMonths(1);
        var summaries = new Mock<IFinancialSummaryService>();
        var balances = new Mock<IMonthlyBalanceQueryService>();
        balances.Setup(service => service.GetMonthlyBalancesForMonthAsync(june))
            .ReturnsAsync([new MonthlyCheckinResponseDTO(1, "June account", AccountType.ASSET, juneBalance)]);
        balances.Setup(service => service.GetMonthlyBalancesForMonthAsync(july))
            .ReturnsAsync([new MonthlyCheckinResponseDTO(2, "July account", AccountType.ASSET, julyBalance)]);
        summaries.Setup(service => service.GetMonthlyNetworthChangeAsync(It.IsAny<DateOnly>()))
            .ReturnsAsync(MonthlyNetworthChangeDTO.Default);
        this.ConfigureServices(services =>
        {
            services.AddSingleton(balances.Object);
            services.AddSingleton(summaries.Object);
            services.AddSingleton(Mock.Of<IMonthlyBalancePersistenceService>());
        });
        return OpenCheckIn();
    }

    private IRenderedComponent<Routes> OpenCheckIn()
    {
        Services.GetRequiredService<NavigationManager>()
            .NavigateTo("/monthly-check-in");

        return Render<Routes>();
    }

    private static IElement CheckingRow(IRenderedComponent<Routes> page)
    {
        return Assert.Single(page.FindAll("tbody tr"), row => row.TextContent.Contains("Checking"));
    }
}
