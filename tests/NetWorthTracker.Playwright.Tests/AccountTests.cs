using Microsoft.Playwright;

namespace NetWorthTracker.Playwright.Tests;

public sealed class AccountTests : BrowserTest
{
    [Fact]
    public async Task Account_filters_show_closed_and_future_accounts()
    {
        await Page.GotoAsync($"{BaseAddress}accounts");

        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions
        {
            Name = "Closed"
        }).ClickAsync();
        await Assertions.Expect(Page.GetByText("Closed Account", new PageGetByTextOptions
        {
            Exact = true
        })).ToBeVisibleAsync();
        await Assertions.Expect(Page.GetByText($"Closed {Clock.GetLocalNow():MMM, yyyy}", new PageGetByTextOptions
        {
            Exact = true
        })).ToBeVisibleAsync();
        await Assertions.Expect(Page.GetByText("Future Account", new PageGetByTextOptions
        {
            Exact = true
        })).Not.ToBeVisibleAsync();

        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions
        {
            Name = "All"
        }).ClickAsync();
        await Assertions.Expect(Page.GetByText("Future Account", new PageGetByTextOptions
        {
            Exact = true
        })).ToBeVisibleAsync();
        await Assertions.Expect(Page.GetByText("Not yet open", new PageGetByTextOptions
        {
            Exact = true
        })).ToBeVisibleAsync();
        var activeAccountRow = Page.GetByRole(AriaRole.Row).Filter(new LocatorFilterOptions
        {
            HasText = "Everyday Checking"
        });
        await Assertions.Expect(activeAccountRow.GetByText("Active", new LocatorGetByTextOptions
        {
            Exact = true
        })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task New_account_is_added_to_the_active_account_list()
    {
        await Page.GotoAsync($"{BaseAddress}accounts");
        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions
        {
            Name = "Add Account"
        }).ClickAsync();
        await Page.Locator("#account-name").FillAsync("Playwright Savings");

        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions
        {
            Name = "Save Account"
        }).ClickAsync();

        await Assertions.Expect(Page.GetByText("Playwright Savings", new PageGetByTextOptions
        {
            Exact = true
        })).ToBeVisibleAsync();
    }
}
