using Microsoft.AspNetCore.Components;

using NetWorthTracker.UI.Components.Icons;

namespace NetWorthTracker.Stories.Stories;

public partial class CustomNavLink_stories
{
    private string ActiveStoryUrl => NavigationManager.ToAbsoluteUri(
        "iframe.html?viewMode=story&id=components-navigation-link--active").AbsoluteUri;

    private readonly RenderFragment _dashboardIcon = builder =>
    {
        builder.OpenComponent<DashboardIcon>(0);
        builder.CloseComponent();
    };
}
