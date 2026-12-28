using Bunit;

using Microsoft.AspNetCore.Components;

using NetWorthTracker.UI.Tests.TestHelpers;

namespace NetWorthTracker.UI.Tests.Feature.Settings;

public sealed class SettingsTests : BunitContext
{
    public SettingsTests()
    {
        this.ConfigureServices(_ =>
        {
        });
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.Setup<string?>("netWorthTrackerTheme.read")
            .SetResult("warm-paper");
    }

    [Fact]
    public async Task Warning_is_shown_when_the_selected_theme_cannot_be_saved()
    {
        JSInterop.Setup<bool>("netWorthTrackerTheme.apply", "sage-ledger").SetResult(false);
        var page = Render<UI.Feature.Settings.Settings>();

        await page.GetByLabelText("Sage Ledger")
            .ChangeAsync(new ChangeEventArgs { Value = "sage-ledger" });

        Assert.Contains("couldn't save", page.GetByRole("status").TextContent);
    }

    [Fact]
    public async Task Selected_theme_is_saved_without_a_warning()
    {
        JSRuntimeInvocationHandler<bool> apply = JSInterop.Setup<bool>("netWorthTrackerTheme.apply", "sage-ledger")
            .SetResult(true);
        IRenderedComponent<UI.Feature.Settings.Settings> page = Render<UI.Feature.Settings.Settings>();

        await page.GetByLabelText("Sage Ledger")
            .ChangeAsync(new ChangeEventArgs { Value = "sage-ledger" });

        Assert.Multiple(() => Assert.Single(apply.Invocations), () => Assert.Empty(page.GetAllByRole("status")));
    }

    [Fact]
    public async Task Warning_clears_when_the_next_theme_is_saved()
    {
        JSInterop.Setup<bool>("netWorthTrackerTheme.apply", "sage-ledger")
            .SetResult(false);
        JSInterop.Setup<bool>("netWorthTrackerTheme.apply", "pine-shadow")
            .SetResult(true);
        IRenderedComponent<UI.Feature.Settings.Settings> page = Render<UI.Feature.Settings.Settings>();
        await page.GetByLabelText("Sage Ledger")
            .ChangeAsync(new ChangeEventArgs { Value = "sage-ledger" });

        await page.GetByLabelText("Pine Shadow")
            .ChangeAsync(new ChangeEventArgs { Value = "pine-shadow" });

        Assert.Empty(page.GetAllByRole("status"));
    }
}
