using Microsoft.Playwright;

namespace NetWorthTracker.Playwright.Tests;

public sealed class MonthlyCheckInTests : BrowserTest
{
    [Fact]
    public async Task Saving_monthly_balance_updates_the_account_and_summary()
    {
        await Page.GotoAsync($"{BaseAddress}monthly-check-in");

        var assetsCard = Page.GetByText("Assets", new PageGetByTextOptions
        {
            Exact = true
        }).Locator("..");
        await Assertions.Expect(assetsCard).ToContainTextAsync("$1,000");

        var savingsRow = Page.GetByRole(AriaRole.Row).Filter(new LocatorFilterOptions
        {
            HasText = "Savings"
        });
        await savingsRow.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions
        {
            Name = "+ Txn"
        }).ClickAsync();
        await Page.Locator("input[type=number]").FillAsync("500");

        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions
        {
            Name = "Save Transaction"
        }).ClickAsync();

        await Assertions.Expect(assetsCard).ToContainTextAsync("$1,500");
        await Assertions.Expect(assetsCard.GetByText("+$600", new LocatorGetByTextOptions
        {
            Exact = true
        })).ToBeVisibleAsync();
        await Assertions.Expect(savingsRow.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions
        {
            Name = "+ Txn"
        })).ToBeDisabledAsync();
    }

    [Fact]
    public async Task Selected_month_is_preserved_when_returning_to_monthly_check_in()
    {
        await Page.GotoAsync($"{BaseAddress}monthly-check-in");
        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions
        {
            Name = "Next month"
        }).ClickAsync();
        var selectedMonth = Clock.GetLocalNow().AddMonths(1).ToString("MMMM yyyy");
        var monthPicker = Page.Locator(".e-date-wrapper input").First;
        await Assertions.Expect(monthPicker).ToHaveValueAsync(selectedMonth);

        await Page.GetByRole(AriaRole.Link, new PageGetByRoleOptions
        {
            Name = "Accounts"
        }).ClickAsync();
        await Page.GetByRole(AriaRole.Link, new PageGetByRoleOptions
        {
            Name = "Monthly Check-in"
        }).ClickAsync();

        await Assertions.Expect(monthPicker).ToHaveValueAsync(selectedMonth);
    }
}
