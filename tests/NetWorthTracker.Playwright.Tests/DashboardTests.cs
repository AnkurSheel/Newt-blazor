using Microsoft.Playwright;

namespace NetWorthTracker.Playwright.Tests;

public sealed class DashboardTests : BrowserTest
{
    [Fact]
    public async Task Monthly_summary_updates_when_another_month_is_selected()
    {
        await Page.GotoAsync(BaseAddress);

        await Assertions.Expect(Page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions
        {
            Name = "Dashboard"
        })).ToBeVisibleAsync();

        var assetsCard = Page.GetByText("Assets", new PageGetByTextOptions
        {
            Exact = true
        }).Locator("..");

        await Assertions.Expect(assetsCard).ToContainTextAsync("$1,000");
        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions
        {
            Name = "Next month"
        }).ClickAsync();
        await Assertions.Expect(assetsCard).ToContainTextAsync("$1,100");
    }
}
