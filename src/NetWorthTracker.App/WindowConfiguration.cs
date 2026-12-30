#if WINDOWS
using Microsoft.Maui.LifecycleEvents;
using Microsoft.UI.Windowing;
#endif

namespace NetWorthTracker.App;

internal static class WindowConfiguration
{
    public static MauiAppBuilder ConfigureWindow(this MauiAppBuilder builder)
    {
#if WINDOWS
        builder.ConfigureLifecycleEvents(events => events.AddWindows(windows => windows.OnWindowCreated(window =>
        {
            if (window.AppWindow.Presenter is OverlappedPresenter presenter)
            {
                presenter.Maximize();
            }
        })));
#endif
        return builder;
    }
}
