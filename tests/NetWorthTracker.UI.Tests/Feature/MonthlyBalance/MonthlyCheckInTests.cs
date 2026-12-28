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
using NetWorthTracker.TestHelpers;
using NetWorthTracker.UI.Common;
using NetWorthTracker.UI.Tests.TestHelpers;

namespace NetWorthTracker.UI.Tests.Feature.MonthlyBalance;

public sealed class MonthlyCheckInTests : BunitContext
{
    [Theory]
    [InlineData(null, "No Data")]
    [InlineData(0, "$0.00")]
    [InlineData(234, "$234.00")]
    public async Task Account_balances_refresh_when_the_next_month_is_selected(int? balance, string expectedBalance)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-NZ");
        var app = OpenCheckInWithBalances(juneBalance: 800m, julyBalance: balance);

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
        var accounts = new Mock<IAccountService>();
        accounts.Setup(service => service.GetActiveAccountsAsync(It.IsAny<DateOnly>()))
            .ReturnsAsync([]);
        var summaries = new Mock<IFinancialSummaryService>();
        summaries.Setup(service => service.GetMonthlySummary(june))
            .ReturnsAsync(new MonthlySummaryDTO(june, 800m, 0m));
        summaries.Setup(service => service.GetMonthlyNetworthChangeAsync(It.IsAny<DateOnly>()))
            .ReturnsAsync(MonthlyNetworthChangeDTO.Default);
        summaries.Setup(service => service.GetMonthlySummary(july))
            .ReturnsAsync(balance is int amount ? new MonthlySummaryDTO(july, amount, 0m) : null);
        this.ConfigureServices(services =>
        {
            services.AddSingleton(accounts.Object);
            services.AddSingleton(Mock.Of<IMonthlyBalanceService>());
            services.AddSingleton(summaries.Object);
        });
        IRenderedComponent<Routes> app = OpenCheckIn();

        await app.GetByRole("button", "Next month")
            .ClickAsync();

        await app.WaitForAssertionAsync(() => Assert.Equal(expectedSummary, NetWorth(app)));
    }

    [Fact]
    public async Task Monthly_check_in_shows_the_new_balance_after_saving()
    {
        var month = new DateOnly(2026, 6, 1);
        const int accountId = 12;
        const decimal amount = 432m;
        var accounts = new Mock<IAccountService>();
        var balances = new Mock<IMonthlyBalanceService>();
        var summaries = new Mock<IFinancialSummaryService>();
        decimal? storedBalance = null;
        accounts.Setup(service => service.GetActiveAccountsAsync(month))
            .ReturnsAsync(() =>
            [
                AccountTestHelpers.CreateAccountResponseDto(5, "Cash", balanceOnDate: 20m),
                AccountTestHelpers.CreateAccountResponseDto(accountId, "Checking", balanceOnDate: storedBalance)
            ]);
        balances.Setup(service => service.AddMonthlyBalanceAsync(
                It.Is<MonthlyBalanceCreateDTO>(balance
                    => balance.AccountId == accountId && balance.BalanceDate == month && balance.Amount == amount)))
            .Callback(() => storedBalance = amount)
            .ReturnsAsync(Result.Success());
        summaries.Setup(service => service.GetMonthlySummary(month))
            .ReturnsAsync(() => new MonthlySummaryDTO(month, 20m + (storedBalance ?? 0m), 0m));
        summaries.Setup(service => service.GetMonthlyNetworthChangeAsync(month))
            .ReturnsAsync(() => new MonthlyNetworthChangeDTO(
                month,
                storedBalance,
                null,
                0m,
                null,
                storedBalance,
                null));
        summaries.Setup(service
                => service.GetChangeDirection(SummaryType.NETWORTH, It.IsAny<MonthlyNetworthChangeDTO>()))
            .Returns(ChangeDirection.Positive);

        this.ConfigureServices(services =>
        {
            services.AddSingleton(accounts.Object);
            services.AddSingleton(balances.Object);
            services.AddSingleton(summaries.Object);
        });
        IRenderedComponent<Routes> page = OpenCheckIn();
        await CheckingRow(page)
            .QuerySelector("button")!.ClickAsync();
        Assert.Contains(
            "Checking",
            page.GetByLabelText("Balance Amount")
                .Closest("[role='dialog']")!.TextContent);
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
        var accounts = new Mock<IAccountService>();
        var summaries = new Mock<IFinancialSummaryService>();
        accounts.Setup(service => service.GetActiveAccountsAsync(june))
            .ReturnsAsync([AccountTestHelpers.CreateAccountResponseDto(name: "June account", balanceOnDate: juneBalance)]);
        summaries.Setup(service => service.GetMonthlyNetworthChangeAsync(It.IsAny<DateOnly>()))
            .ReturnsAsync(MonthlyNetworthChangeDTO.Default);
        accounts.Setup(service => service.GetActiveAccountsAsync(july))
            .ReturnsAsync([AccountTestHelpers.CreateAccountResponseDto(name: "July account", balanceOnDate: julyBalance)]);
        this.ConfigureServices(services =>
        {
            services.AddSingleton(accounts.Object);
            services.AddSingleton(Mock.Of<IMonthlyBalanceService>());
            services.AddSingleton(summaries.Object);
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
