using Bunit;

using NetWorthTracker.UI.Feature.Account;

namespace NetWorthTracker.UI.Tests.Feature.Account;

public sealed class AccountNameTests : BunitContext
{
    [Fact]
    public void Account_name_is_visible_and_available_in_tooltip()
    {
        IRenderedComponent<AccountName> component =
            Render<AccountName>(parameters => parameters.Add(x => x.Name, "Everyday account"));

        var name = component.Find("span");
        Assert.Multiple(
            () => Assert.Equal("Everyday account", name.TextContent.Trim()),
            () => Assert.Equal("Everyday account", name.GetAttribute("title")));
    }
}
