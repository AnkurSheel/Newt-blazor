using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.UI.Common;
using NetWorthTracker.UI.Tests.TestHelpers;

namespace NetWorthTracker.UI.Tests.Common;

public sealed class CheckInNavigationTests : BunitContext
{
    private static readonly DateOnly July = new(2026, 7, 1);
    private readonly Mock<IMonthlyBalanceQueryService> _balances = new();

    public CheckInNavigationTests()
    {
        var accounts = new Mock<IAccountQueryService>();
        accounts.Setup(service => service.GetAccountsAsync()).ReturnsAsync([]);
        _balances.Setup(service => service.GetMonthlyBalancesForMonthAsync(July.AddMonths(-1)))
            .ReturnsAsync([new MonthlyCheckinResponseDTO(1, "June account", AccountType.ASSET, null)]);
        _balances.Setup(service => service.GetMonthlyBalancesForMonthAsync(July)).ReturnsAsync([]);
        var summaries = new Mock<IFinancialSummaryService>();
        summaries.Setup(service => service.GetMonthlyNetworthChangeAsync(It.IsAny<DateOnly>()))
            .ReturnsAsync(MonthlyNetworthChangeDTO.Default);

        this.ConfigureServices(services =>
        {
            services.AddSingleton(accounts.Object);
            services.AddSingleton(Mock.Of<IAccountPersistenceService>());
            services.AddSingleton(_balances.Object);
            services.AddSingleton(summaries.Object);
            services.AddSingleton(Mock.Of<IMonthlyBalancePersistenceService>());
        });
    }

    [Fact]
    public async Task Accounts_page_opens_from_check_in_when_the_month_has_no_active_accounts()
    {
        var app = OpenCheckIn();

        await app.GetByRole("button", "Next month").ClickAsync();
        NavigateThrough(app, "Go to Accounts");

        await app.WaitForAssertionAsync(() => Assert.Single(app.GetAllByRole("button", "Add Account")));
    }

    [Fact]
    public async Task Selected_month_is_preserved_when_returning_to_check_in_from_accounts()
    {
        _balances.Setup(service => service.GetMonthlyBalancesForMonthAsync(July))
            .ReturnsAsync([new MonthlyCheckinResponseDTO(2, "July account", AccountType.ASSET, null)]);
        var app = OpenCheckIn();
        await app.GetByRole("button", "Next month").ClickAsync();
        NavigateThrough(app, "Account Management");
        await app.WaitForAssertionAsync(() => Assert.Single(app.GetAllByRole("button", "Add Account")));

        NavigateThrough(app, "Monthly Check-in");

        await app.WaitForAssertionAsync(() => Assert.Single(
            app.FindAll("tbody tr"), row => row.TextContent.Contains("July account")));
    }

    private IRenderedComponent<Routes> OpenCheckIn()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/monthly-check-in");
        return Render<Routes>();
    }

    private void NavigateThrough(IRenderedComponent<Routes> app, string name)
    {
        var target = app.GetByRole("link", name).GetAttribute("href");
        Services.GetRequiredService<NavigationManager>().NavigateTo(Assert.IsType<string>(target));
    }
}
