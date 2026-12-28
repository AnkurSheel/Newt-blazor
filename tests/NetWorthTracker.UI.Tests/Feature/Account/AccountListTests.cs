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
using NetWorthTracker.UI.Tests.TestHelpers;

namespace NetWorthTracker.UI.Tests.Feature.Account;

public sealed class AccountListTests : BunitContext
{
    private static readonly DateOnly June = new(2026, 6, 1);
    private readonly Mock<IAccountService> _accounts = new();

    public AccountListTests()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(2), "Test", "Test");
        var clock = new FixedClock(
            new DateTimeOffset(
                2026,
                5,
                31,
                23,
                0,
                0,
                TimeSpan.Zero),
            zone);
        _accounts.Setup(service => service.GetActiveAccountsAsync(June))
            .ReturnsAsync([AccountTestHelpers.CreateAccountResponseDto(name: "Active account")]);

        this.ConfigureServices(services =>
        {
            services.AddSingleton(_accounts.Object);
            services.AddSingleton<TimeProvider>(clock);
        });
    }

    [Fact]
    public async Task Closed_accounts_use_the_new_local_month_even_when_it_is_still_last_month_in_utc()
    {
        _accounts.Setup(service => service.GetClosedAccountsAsync(June))
            .ReturnsAsync([AccountTestHelpers.CreateAccountResponseDto(name: "June closure", closedDate: June)]);
        _accounts.Setup(service => service.GetClosedAccountsAsync(June.AddMonths(-1)))
            .ReturnsAsync(
                [AccountTestHelpers.CreateAccountResponseDto(name: "May closure", closedDate: June.AddMonths(-1))]);
        IRenderedComponent<Routes> page = OpenAccounts();

        await page.GetByRole("button", "Closed")
            .ClickAsync();

        await page.WaitForAssertionAsync(() =>
        {
            var row = Assert.Single(AccountRows(page));
            Assert.Contains("June closure", row.TextContent);
        });
    }

    [Fact]
    public async Task Accounts_that_open_in_the_future_appear_in_the_all_accounts_view()
    {
        _accounts.Setup(service => service.GetAccountsAsync(June))
            .ReturnsAsync([AccountTestHelpers.CreateAccountResponseDto(3, "Future account", June.AddMonths(1))]);
        IRenderedComponent<Routes> page = OpenAccounts();

        await page.GetByRole("button", "All")
            .ClickAsync();

        await page.WaitForAssertionAsync(() => Assert.NotNull(AccountRow(page, "Future account")));
    }

    [Fact]
    public async Task Closing_dates_are_shown_only_for_closed_accounts_in_the_all_view()
    {
        _accounts.Setup(service => service.GetAccountsAsync(June))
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
    public async Task New_debt_account_appears_in_the_active_accounts_list_after_saving()
    {
        var opening = June.AddMonths(-1);
        var active = new List<AccountResponseDTO>();
        _accounts.Setup(service => service.GetActiveAccountsAsync(June))
            .ReturnsAsync(() => active.ToArray());
        _accounts.Setup(service
                => service.AddAccountAsync(It.Is<AccountCreateDTO>(account => account.OpenDate == opening)))
            .Callback<AccountCreateDTO>(account => active.Add(
                AccountTestHelpers.CreateAccountResponseDto(
                    name: account.Name,
                    openDate: account.OpenDate,
                    type: account.Type)))
            .ReturnsAsync(Result.Success());
        IRenderedComponent<Routes> page = OpenAccounts();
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
