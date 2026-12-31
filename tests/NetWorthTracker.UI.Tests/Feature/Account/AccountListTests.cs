using System.Globalization;

using AngleSharp.Dom;

using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Results;
using NetWorthTracker.TestHelpers;
using NetWorthTracker.UI.Common;
using NetWorthTracker.UI.Components;
using NetWorthTracker.UI.Feature.Account;
using NetWorthTracker.UI.Tests.TestHelpers;

namespace NetWorthTracker.UI.Tests.Feature.Account;

public sealed class AccountListTests : BunitContext
{
    private static readonly DateOnly June = new(2026, 6, 1);
    private readonly Mock<IAccountClosureQueryService> _closureQueries = new();
    private readonly Mock<IAccountPersistenceService> _persistence = new();
    private readonly Mock<IAccountQueryService> _accounts = new();

    public AccountListTests()
    {
        this.ConfigureServices(services =>
        {
            services.AddSingleton(_accounts.Object);
            services.AddSingleton(_closureQueries.Object);
            services.AddSingleton(_persistence.Object);
        });
    }

    private async Task<IRenderedComponent<Routes>> OpenClosureAsync(DateOnly? latest = null, DateOnly? current = null)
    {
        var account = AccountTestHelpers.CreateAccountResponseDto(1, "Savings");
        _accounts.SetupSequence(service => service.GetAccountsAsync())
            .ReturnsAsync([account])
            .ReturnsAsync([account with { ClosedDate = June }]);
        _closureQueries.Setup(service => service.GetAccountClosureEligibilityAsync(1))
            .ReturnsAsync(new AccountClosureEligibility(account.OpenDate, latest, current ?? June));
        IRenderedComponent<Routes> page = OpenAccounts();
        await page.GetByRole("button", "Actions for Savings")
            .ClickAsync();
        await page.GetByText("Close account")
            .ClickAsync();

        return page;
    }

    [Fact]
    public async Task Current_balance_blocks_closure_until_the_following_month()
    {
        var december = new DateOnly(2026, 12, 1);
        IRenderedComponent<Routes> page = await OpenClosureAsync(december, december);

        IRenderedComponent<CloseAccountModal> dialog = page.FindComponent<CloseAccountModal>();
        Assert.Contains(
            "January 2027",
            dialog.GetByRole("alert")
                .TextContent);
        Assert.Empty(dialog.FindComponents<MonthYearPicker>());
        Assert.Empty(page.GetAllByRole("button", "Close account"));
    }

    [Fact]
    public async Task Cancel_dismisses_closure_without_saving()
    {
        IRenderedComponent<Routes> page = await OpenClosureAsync();

        await page.GetByRole("button", "Cancel")
            .ClickAsync();

        Assert.Empty(page.FindComponents<CloseAccountModal>());
        _persistence.Verify(service => service.CloseAccountAsync(1, It.IsAny<DateOnly>()), Times.Never);
    }

    [Fact]
    public async Task Failed_closure_keeps_the_dialog_open_with_an_error()
    {
        _persistence.Setup(service => service.CloseAccountAsync(1, June))
            .ReturnsAsync(Result.Failure(AccountErrors.ClosureUnavailable));
        IRenderedComponent<Routes> page = await OpenClosureAsync();

        await page.GetByRole("button", "Close account")
            .ClickAsync();

        IRenderedComponent<CloseAccountModal> dialog = page.FindComponent<CloseAccountModal>();
        Assert.Contains(
            AccountErrors.ClosureUnavailable.Message,
            dialog.GetByRole("alert")
                .TextContent);
    }

    [Fact]
    public async Task Closing_an_account_refreshes_active_accounts_and_links_to_closed_accounts()
    {
        _persistence.Setup(service => service.CloseAccountAsync(1, June))
            .ReturnsAsync(Result.Success());
        IRenderedComponent<Routes> page = await OpenClosureAsync(June.AddMonths(-1));

        await page.GetByRole("button", "Close account")
            .ClickAsync();

        await page.WaitForAssertionAsync(() => Assert.Empty(page.FindComponents<AccountActions>()));
        await page.GetByRole("button", "View closed")
            .ClickAsync();
        Assert.Equal("Jun 2026", AccountCell(page, "Savings", "Closed Date"));
    }

    [Fact]
    public void Active_filter_includes_future_openings_and_excludes_future_closures()
    {
        _accounts.Setup(service => service.GetAccountsAsync())
            .ReturnsAsync(
            [
                AccountTestHelpers.CreateAccountResponseDto(1, "Future opening", new DateOnly(2099, 1, 1)),
                AccountTestHelpers.CreateAccountResponseDto(2, "Future closure", closedDate: new DateOnly(2099, 1, 1))
            ]);

        IRenderedComponent<Routes> page = OpenAccounts();

        Assert.Contains(
            "Future opening",
            Assert.Single(AccountRows(page))
                .TextContent);
    }

    [Fact]
    public async Task Closed_filter_includes_past_and_future_closures_and_excludes_open_accounts()
    {
        _accounts.Setup(service => service.GetAccountsAsync())
            .ReturnsAsync(
            [
                AccountTestHelpers.CreateAccountResponseDto(1, "Open"),
                AccountTestHelpers.CreateAccountResponseDto(2, "Past closure", closedDate: June.AddMonths(-1)),
                AccountTestHelpers.CreateAccountResponseDto(3, "Future closure", closedDate: new DateOnly(2099, 1, 1))
            ]);
        IRenderedComponent<Routes> page = OpenAccounts();

        await page.GetByRole("button", "Closed")
            .ClickAsync();

        Assert.Collection(
            AccountRows(page),
            row => Assert.Contains("Past closure", row.TextContent),
            row => Assert.Contains("Future closure", row.TextContent));
    }

    [Fact]
    public async Task Returning_to_active_shows_the_open_account_without_reloading()
    {
        _accounts.Setup(service => service.GetAccountsAsync())
            .ReturnsAsync(
            [
                AccountTestHelpers.CreateAccountResponseDto(1, "Open"),
                AccountTestHelpers.CreateAccountResponseDto(2, "Closed", closedDate: June)
            ]);
        IRenderedComponent<Routes> page = OpenAccounts();

        await page.GetByRole("button", "Closed")
            .ClickAsync();
        await page.GetByRole("button", "All")
            .ClickAsync();
        await page.GetByRole("button", "Active")
            .ClickAsync();

        Assert.Contains(
            "Open",
            Assert.Single(AccountRows(page))
                .TextContent);
        _accounts.Verify(service => service.GetAccountsAsync(), Times.Once);
    }

    [Fact]
    public async Task Closing_dates_are_shown_only_for_closed_accounts_in_the_all_view()
    {
        _accounts.Setup(service => service.GetAccountsAsync())
            .ReturnsAsync(
            [
                AccountTestHelpers.CreateAccountResponseDto(1, "Open account"),
                AccountTestHelpers.CreateAccountResponseDto(2, "Closed account", closedDate: June)
            ]);
        IRenderedComponent<Routes> page = OpenAccounts();

        await page.GetByRole("button", "All")
            .ClickAsync();

        await page.WaitForAssertionAsync(() =>
        {
            Assert.Multiple(
                () => Assert.Equal(
                    June.ToString("MMM yyyy", CultureInfo.CurrentCulture),
                    AccountCell(page, "Closed account", "Closed Date")),
                () => Assert.Empty(AccountCell(page, "Open account", "Closed Date")));
        });
    }

    [Fact]
    public async Task Saving_a_debt_account_refreshes_the_list_and_preserves_the_all_filter()
    {
        var opening = June.AddMonths(-1);
        var accounts = new List<AccountResponseDTO>
        {
            AccountTestHelpers.CreateAccountResponseDto(2, "Closed savings", closedDate: June)
        };
        _accounts.Setup(service => service.GetAccountsAsync())
            .ReturnsAsync(() => accounts.ToArray());
        _persistence.Setup(service
                => service.AddAccountAsync(It.Is<AccountCreateDTO>(account => account.OpenDate == opening)))
            .Callback<AccountCreateDTO>(account => accounts.Add(
                AccountTestHelpers.CreateAccountResponseDto(
                    name: account.Name,
                    openDate: account.OpenDate,
                    type: account.Type)))
            .ReturnsAsync(Result.Success());
        IRenderedComponent<Routes> page = OpenAccounts();
        await page.GetByRole("button", "All")
            .ClickAsync();
        await page.GetByRole("button", "Add Account")
            .ClickAsync();
        await page.GetByLabelText("Account Name")
            .ChangeAsync(new ChangeEventArgs { Value = "Mortgage" });
        IRenderedComponent<EnumDropDownList<AccountType>> type = page.FindComponent<EnumDropDownList<AccountType>>();
        await page.InvokeAsync(() => type.Instance.ValueChanged.InvokeAsync(AccountType.LIABILITY));
        await PickerInteraction.ChangeMonthAsync(page, "Open Date", opening);

        await page.GetByRole("button", "Save Account")
            .ClickAsync();

        await page.WaitForAssertionAsync(() =>
        {
            Assert.NotNull(AccountRow(page, "Closed savings"));
            Assert.Equal("Liability", AccountCell(page, "Mortgage", "Type"));
            Assert.Empty(page.GetAllByRole("button", "Save Account"));
        });
    }

    private IRenderedComponent<Routes> OpenAccounts()
    {
        Services.GetRequiredService<NavigationManager>()
            .NavigateTo("/accounts");

        return Render<Routes>();
    }

    private static IEnumerable<IElement> AccountRows(IRenderedComponent<Routes> page)
    {
        return page.GetAllByRole("row")
            .Where(row => row.QuerySelector("[role='gridcell']") != null);
    }

    private static IElement AccountRow(IRenderedComponent<Routes> page, string name)
    {
        return Assert.Single(
            AccountRows(page),
            row => row.QuerySelectorAll("[role='gridcell']")
                .Any(cell => cell.TextContent.Trim() == name));
    }

    private static string AccountCell(IRenderedComponent<Routes> page, string name, string column)
    {
        // Syncfusion appends sort instructions to the header text.
        var header = Assert.Single(
            page.GetAllByRole("columnheader"),
            element => element.TextContent.StartsWith(column, StringComparison.Ordinal));
        var index = header.GetAttribute("aria-colindex");

        return Assert.Single(
                AccountRow(page, name)
                    .QuerySelectorAll("[role='gridcell']"),
                cell => cell.GetAttribute("aria-colindex") == index)
            .TextContent.Trim();
    }
}
